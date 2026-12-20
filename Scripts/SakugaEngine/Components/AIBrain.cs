using Godot;
using SakugaEngine.Game;
using SakugaEngine.Resources;
using SakugaEngine.Global;
using System;

namespace SakugaEngine
{
    [GlobalClass]
    public partial class AIBrain : Node
    {
        private SakugaActor _owner;

        private BotMode mode = BotMode.AGGRESSIVE;
        private AIBehavior currentBehavior;
        private int tick = 0;
        private int tickLimit = 1;
        private int inputTick = 0;
        private int inputTickLimit = 1;
        private int[] currentCommandList = new int[1];
        private int currentCommand = 0;
        private int currentInputIndex = 0;
        public bool canAdvance;
        public bool inputFinished = true;
        public bool blocking;
        private HitType lastBlockIncoming;
        public bool teching;
        public HitType proximityHit;

        private AIData data => _owner.Data._aiData;

        public void Initialize(SakugaActor owner, BotDifficulty difficulty)
        {
            _owner = owner;

            //A character with no AI data at all must not throw before the fallback can help: with
            //nothing to read there is nothing to play, so say so once and leave the brain inert.
            if (_owner.Data == null || data == null)
            {
                GD.PushError($"{_owner.Name}: no AI data on this character, the CPU has nothing to play.");
                currentBehavior = null;
                return;
            }

            switch (difficulty)
            {
                case BotDifficulty.BEGINNER:
                    currentBehavior = data.BehaviorBeginner;
                    break;
                case BotDifficulty.EASY:
                    currentBehavior = data.BehaviorEasy;
                    break;
                case BotDifficulty.MEDIUM:
                    currentBehavior = data.BehaviorMedium;
                    break;
                case BotDifficulty.HARD:
                    currentBehavior = data.BehaviorHard;
                    break;
                case BotDifficulty.VERY_HARD:
                    currentBehavior = data.BehaviorVeryHard;
                    break;
                case BotDifficulty.PRO:
                    currentBehavior = data.BehaviorPro;
                    break;
            }

            //A level with no asset of its own must never hand the brain a null behaviour: the CPU
            //would throw on its first decision and never move. Easy is the authored floor, and if
            //even that is missing any authored behaviour beats none.
            if (currentBehavior == null) currentBehavior = data.BehaviorEasy;
            if (currentBehavior == null) currentBehavior = FirstBehavior();
            if (currentBehavior == null)
                GD.PushError($"{_owner.Name}: no AI behaviour asset on {data.ResourcePath}, the CPU has nothing to play.");
        }

        //Last resort so a half-filled AIData cannot freeze the opponent
        private AIBehavior FirstBehavior()
        {
            AIBehavior[] all =
            {
                data.BehaviorBeginner, data.BehaviorEasy, data.BehaviorMedium,
                data.BehaviorHard, data.BehaviorVeryHard, data.BehaviorPro
            };
            foreach (AIBehavior behavior in all)
                if (behavior != null) return behavior;
            return null;
        }

        private int UpdateDecisionRateFree()
        {
            return RNG.Next(currentBehavior.DecisionRateFree.X, currentBehavior.DecisionRateFree.Y + 1);
        }

        private int UpdateDecisionRateBusy()
        {
            return RNG.Next(currentBehavior.DecisionRateBusy.X, currentBehavior.DecisionRateBusy.Y + 1);
        }

        private int SetInputRandomWaitTime()
        {
            return RNG.Next(currentBehavior.InputRandomness.X, currentBehavior.InputRandomness.Y + 1);
        }

        public void Reset()
        {
            if (!_owner.Body.ProximityBlocked)
            {
                currentCommandList = new int[1];
                blocking = false;
            }
            currentCommand = 0;
            currentInputIndex = 0;
            teching = false;
            canAdvance = false;
            inputFinished = true;
        }

        //Reactive blocking. The AI used to block only when a PROXIMITY_BLOCK hitbox touched it, and
        //no fighter in this project ships one, so it never blocked at all. An opponent with a live
        //hitbox inside the AI's near range is the signal the proximity box stood in for.
        private bool TryBlock(out HitType incoming)
        {
            incoming = HitType.MEDIUM;
            if (_owner.Body.ProximityBlocked)
            {
                incoming = proximityHit;
                return true;
            }

            SakugaActor opponent = _owner.GetOpponent(0);
            if (opponent == null || opponent.Body == null) return false;
            if (opponent.Body.CurrentHitbox == null || opponent.Body.CurrentHitbox.HitboxData == null) return false;
            if (!TryIncomingHitType(opponent, out incoming)) return false;

            Vector2I distance = GlobalFunctions.Distance(_owner.Body.FixedPosition, opponent.Body.FixedPosition);
            return distance.X <= currentBehavior.NearActions.HorizontalDistance;
        }

        //The type of the hitbox the opponent is holding out, so the AI can pick the high or low
        //guard instead of always standing.
        private static bool TryIncomingHitType(SakugaActor opponent, out HitType type)
        {
            type = HitType.MEDIUM;
            HitboxElement[] boxes = opponent.Body.CurrentHitbox.HitboxData.Hitboxes;
            if (boxes == null) return false;

            for (int i = 0; i < boxes.Length; i++)
            {
                if (boxes[i].HitboxType != HitboxType.HITBOX) continue;
                AttackProfile profile = opponent.Body.GetAttackProfile(boxes[i].SelectedAttackProfile);
                if (profile == null) continue;
                type = profile.HitType;
                return true;
            }
            return false;
        }

        public void SelectCommand()
        {
            //Ignore AI behavior if the round ended
            if (_owner.IsKO()) return;
            if (_owner.GetOpponent(0).IsKO()) return;

            //The hit reaction is the only state that keeps a command of its own; once it is over,
            //the tech decision it made is spent and the next decision is free again.
            if (teching && _owner.StateManager.CurrentStateType() != StateType.HIT_REACTION) teching = false;

            //if ((currentCommand > 0 || currentInputIndex > 0 && !canAdvance) && _owner.StateMachine.CurrentMove < 0)
            //{ Reset(); }
            //bool MoveEnded = (currentCommand == 0 || currentCommand >= currentCommandList.Length) && currentInputIndex == 0;
            //if (!MoveEnded) { tick = 0; return; }

            //Reset the values if the character is busy
            if (_owner.StateManager.CurrentStateType() > StateType.MOVEMENT)
            {
                if (_owner.StateManager.CurrentStateType() == StateType.HIT_REACTION)
                {
                    if (!teching)
                    {
                        if (_owner.IsGrabbed() && _owner.Hitstop.IsRunning())
                        {
                            int rnd = RNG.Next(0, 10);
                            if (rnd < currentBehavior.TechingRate)
                                currentCommandList = new int[] { data.ThrowEscapeAction };

                            teching = true;
                        }
                        else if (_owner.Hitstun.IsRunning())
                        {
                            int rnd = RNG.Next(0, 10);
                            if (rnd < currentBehavior.TechingRate)
                            {
                                rnd = RNG.Next(0, 10);
                                currentCommandList = new int[1];
                                switch (mode)
                                {
                                    default:
                                        break;
                                    case BotMode.AGGRESSIVE:
                                        if (rnd < currentBehavior.TechingRate)
                                            currentCommandList[0] = data.ForwardRecoveryAction;
                                        else
                                            currentCommandList[0] = data.BackRecoveryAction;
                                        break;
                                    case BotMode.DEFENSIVE:
                                        if (rnd < currentBehavior.TechingRate)
                                            currentCommandList[0] = data.BackRecoveryAction;
                                        else
                                            currentCommandList[0] = data.ForwardRecoveryAction;
                                        break;
                                }
                                
                                
                            }
                            teching = true;
                        }
                        
                        return;
                    }
                }
                //A tech or recovery chosen during the hit reaction has to survive the frames
                //after it: Reset() replaces the list with a one-element list of action 0, so the
                //AI used to input "forward" instead of the recovery it had picked.
                if (_owner.StateManager.CurrentStateType() > StateType.COMBAT && !teching) Reset();

                tick = 0;
                return;
            }
            else if (TryBlock(out HitType incoming)) //And allow them to defend themselves if free
            {
                //A new attack at a different height is a new decision: the latch used to hold
                //for the whole string, so a low after a high was never re-rolled or re-guarded.
                if (!blocking || incoming != lastBlockIncoming)
                {
                    Reset();
                    int rnd = RNG.Next(0, 10);
                    if (rnd < currentBehavior.BlockingRate)
                    {
                        int blockStateMachine = incoming == HitType.LOW ? data.LowBlockAction : data.HighBlockAction;
                        currentCommandList = new int[] { blockStateMachine };
                    }
                    else
                    {
                        //Failed roll: stand still. Reset() leaves action 0 in the list, which
                        //is Move Forward, so a CPU that decided not to block walked into the hit.
                        currentCommandList = new int[] { -1 };
                    }

                    blocking = true;
                    lastBlockIncoming = incoming;
                }
                tick = 0;
                tickLimit = 1;
                inputTick = 0;
                inputTickLimit = 1;
                return;
            }

            //No incoming hitbox any more: the next attack gets a fresh block roll.
            blocking = false;

            //If a command is still running, let it do its thing
            if ((currentCommand >= currentCommandList.Length || (currentCommand >= 0 && inputFinished && !canAdvance
                && !data.Actions[currentCommandList[currentCommand]].AutoAdvance)) && _owner.StanceManager.CurrentMove < 0)
            { Reset(); }
            bool MoveEnded = (currentCommand == 0 || currentCommand >= currentCommandList.Length) && currentInputIndex == 0;
            //GD.Print($"{currentCommand == 0 || currentCommand >= currentCommandList.Length}, {currentInputIndex == 0}");
            if (!MoveEnded) { tick = 0; return; }

            //Advance decision tick
            //Select a different decision range depending on the character's availability
            tick++;
            if (tick <= tickLimit) return;
            else
            {
                if (_owner.StanceManager.CurrentMove < 0)
                    tickLimit = UpdateDecisionRateFree();
                else
                    tickLimit = UpdateDecisionRateBusy();

                tick = 0;
            }

            //Store previous values
            int[] previousCommandList = currentCommandList;
            int previousCommand = currentCommand;
            int previousInputIndex = currentInputIndex;

            Reset();

            Vector2I distance = GlobalFunctions.Distance(_owner.Body.FixedPosition, _owner.GetOpponent(0).Body.FixedPosition);

            //Select command pack based on distance
            AIActionPack selectedList = currentBehavior.NearActions;
            if (distance.X > currentBehavior.NearActions.HorizontalDistance &&
                distance.X <= currentBehavior.MidActions.HorizontalDistance)
                selectedList = currentBehavior.MidActions;
            else if (distance.X > currentBehavior.MidActions.HorizontalDistance &&
                distance.X <= currentBehavior.FarActions.HorizontalDistance)
                selectedList = currentBehavior.FarActions;
            else if (distance.X > currentBehavior.FarActions.HorizontalDistance)
                selectedList = currentBehavior.DistantActions;

            mode = _owner.Parameters.Health.CurrentValue < currentBehavior.LowHealth ? BotMode.DEFENSIVE : BotMode.AGGRESSIVE;

            //Select a move right after
            if (selectedList.Conditions.Length == 1)
            {
                currentCommandList = selectedList.Conditions[0].ActionsList;
            }
            else
            {
                int prevDistX = 0;
                int prevDistY = 0;
                bool movePredicted = false;
                for (int i = 0; i < selectedList.Conditions.Length; i++)
                {
                    //Check correct surface
                    bool correctSurface = (selectedList.Conditions[i].UseOnGround && _owner.Body.IsOnGround) ||
                                        (selectedList.Conditions[i].UseOnAir && !_owner.Body.IsOnGround) ||
                                        (selectedList.Conditions[i].UseOnGround && selectedList.Conditions[i].UseOnAir);
                    if (!correctSurface) continue;

                    //Check super gauge
                    bool enoughSuperGauge = selectedList.Conditions[i].SuperGaugeRequired <= _owner.Parameters.SuperGauge.CurrentValue;
                    if (!enoughSuperGauge) continue;

                    //Check distance for each command
                    bool isSameX = selectedList.Conditions[i].Distance.X == prevDistX;
                    bool ignoreY = selectedList.Conditions[i].Distance.Y == 0;
                    bool checkFar = (isSameX || distance.X > prevDistX) && (ignoreY || distance.Y >= prevDistY);
                    bool checkClose = distance.X <= selectedList.Conditions[i].Distance.X &&
                                                (ignoreY || distance.Y <= selectedList.Conditions[i].Distance.Y);
                    if (!checkFar || !checkClose) continue;

                    //Allow the CPU to react according to the flags
                    if (currentBehavior.PredictionQuality > 0)
                    {
                        if ((selectedList.Conditions[i].CounterFlags & _owner.StateManager.GetCurrentState().AIFlags) != 0)
                        {
                            int rnd = RNG.Next(0, 10);
                            if (rnd <= currentBehavior.PredictionQuality - 1)
                            {
                                currentCommandList = selectedList.Conditions[i].ActionsList;
                                movePredicted = true;
                            }
                        }
                    }
                    if (movePredicted) continue;

                    //If failed, select a new move randomly
                    if (i > 0)
                    {
                        if (selectedList.Conditions[i].Probability == 0) continue;

                        int probability = VariableProbability(selectedList.Conditions[i]);
                        int rnd = RNG.Next(0, 10);
                        if (rnd > probability - 1) continue;
                    }

                    currentCommandList = selectedList.Conditions[i].ActionsList;
                    prevDistX = selectedList.Conditions[i].Distance.X;
                    prevDistY = selectedList.Conditions[i].Distance.Y;
                }
            }

            //If the new move is the same as the previous one, just keep moving
            if (CompareCommands(currentCommandList, previousCommandList))
            {
                currentCommand = previousCommand;
                currentInputIndex = previousInputIndex;
            }

            inputTick = 0;
            inputTickLimit = SetInputRandomWaitTime();
        }

        public void UpdateCommand()
        {
            if (currentCommandList == null || currentCommandList.Length <= 0)
            { _owner.Inputs.InsertToHistory(0); return; }

            if (currentCommand >= currentCommandList.Length)
            { _owner.Inputs.InsertToHistory(0); return; }

            int curr = currentCommandList[currentCommand];
            if (curr < 0) { _owner.Inputs.InsertToHistory(0); return; }

            //Teching and recovery swap the list without rewinding, so the old index can be past the end
            if (currentInputIndex >= data.Actions[curr].Inputs.Length) currentInputIndex = 0;

            inputTick++;
            inputFinished = currentInputIndex >= data.Actions[curr].Inputs.Length - 1;
            _owner.Inputs.InsertToHistory(GenerateInput(data.Actions[curr].Inputs[currentInputIndex]));

            if (inputTick <= inputTickLimit) return;
            else
            {
                inputTickLimit = SetInputRandomWaitTime();
                inputTick = 0;
            }
            currentInputIndex++;
            currentInputIndex = Mathf.Clamp(currentInputIndex, 0, data.Actions[curr].Inputs.Length - 1);

            if (inputFinished && (canAdvance || data.Actions[curr].AutoAdvance) && currentCommand < currentCommandList.Length)
            {
                currentCommand++;
                currentInputIndex = 0;
                canAdvance = false;
            }
        }

        private int VariableProbability(AICondition condition)
        {
            int prob = 0;
            switch (mode)
            {
                default:
                    break;
                case BotMode.AGGRESSIVE:
                    switch (condition.ActionMode)
                    {
                        default:
                            break;
                        case BotMode.AGGRESSIVE:
                            prob += 1;
                            break;
                        case BotMode.DEFENSIVE:
                            prob -= 2;
                            break;
                    }
                    break;
                case BotMode.DEFENSIVE:
                    switch (condition.ActionMode)
                    {
                        default:
                            break;
                        case BotMode.AGGRESSIVE:
                            prob -= 2;
                            break;
                        case BotMode.DEFENSIVE:
                            prob += 1;
                            break;
                    }
                    break;
            }

            int result = condition.Probability + prob;
            if (result > 10) result = 10;
            else if (result < 0) result = 0;

            return result;
        }

        private bool CompareCommands(int[] c1, int[] c2)
        {
            if (c1 == null || c2 == null) return false;
            if (c1.Length == 0 || c2.Length == 0) return false;
            if (c1.Length != c2.Length) return false;

            for (int i = 0; i < c1.Length; i++)
            {
                if (c1[i] != c2[i]) return false;
            }

            return true;
        }

        private PlayerInputs GenerateInput(AIInput input)
        {
            PlayerInputs result = 0;

            bool side = _owner.Body.IsLeftSide;

            PlayerInputs left = side ? PlayerInputs.LEFT : PlayerInputs.RIGHT;
            PlayerInputs right = side ? PlayerInputs.RIGHT : PlayerInputs.LEFT;

            // Directional inputs
            if ((input.Direction & DirectionalInputs.UP) > 0)
                result |= PlayerInputs.UP;
            if ((input.Direction & DirectionalInputs.DOWN) > 0)
                result |= PlayerInputs.DOWN;
            if ((input.Direction & DirectionalInputs.LEFT) > 0)
                result |= left;
            if ((input.Direction & DirectionalInputs.RIGHT) > 0)
                result |= right;
            
            // Face button inputs
            if ((input.Buttons & ButtonInputs.FACE_A) > 0)
                result |= PlayerInputs.FACE_A;
            if ((input.Buttons & ButtonInputs.FACE_B) > 0)
                result |= PlayerInputs.FACE_B;
            if ((input.Buttons & ButtonInputs.FACE_C) > 0)
                result |= PlayerInputs.FACE_C;
            if ((input.Buttons & ButtonInputs.FACE_D) > 0)
                result |= PlayerInputs.FACE_D;

            if ((input.Buttons & ButtonInputs.FACE_E) > 0)
                result |= PlayerInputs.FACE_E;
            //F, G and H are real buttons on the input map; the AI dropped them, so a move bound to
            //one could never be played by the CPU.
            if ((input.Buttons & ButtonInputs.FACE_F) > 0)
                result |= PlayerInputs.FACE_F;
            if ((input.Buttons & ButtonInputs.FACE_G) > 0)
                result |= PlayerInputs.FACE_G;
            if ((input.Buttons & ButtonInputs.FACE_H) > 0)
                result |= PlayerInputs.FACE_H;
            return result;
        }
    }
}
