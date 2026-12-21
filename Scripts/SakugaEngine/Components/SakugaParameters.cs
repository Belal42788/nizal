using Godot;
using SakugaEngine.Global;
using SakugaEngine.Resources;

namespace SakugaEngine
{
    [GlobalClass]
    public partial class SakugaParameters : Node
    {
        protected SakugaActor _owner;
        [Export] public SakugaHealth Health;
        [Export] public SakugaSuperGauge SuperGauge;
        [Export] public SakugaBurstGauge BurstGauge;
        [Export] public SakugaSuperArmor SuperArmor;
        [Export] public SakugaProrations Prorations;
        [Export] public CombatTracker Tracker;
        [Export] public FrameTimer[] Timers;
        [Export] public CustomVariable[] Variables;
        [Export] public SoundQueue[] SoundSources;

        public override void _Ready() => ResolveArrays();

        //Exported node arrays arrive null from an exported pack; resolve them from
        //the scene tree (Timers/, Variables/, ../Graphics/Sounds/) in child order,
        //which matches the authored export order.
        private void ResolveArrays()
        {
            if (Timers == null || Timers.Length == 0)
                Timers = ChildrenOf<FrameTimer>(GetNodeOrNull("Timers"));
            if (Variables == null || Variables.Length == 0)
                Variables = ChildrenOf<CustomVariable>(GetNodeOrNull("Variables"));
            if (SoundSources == null || SoundSources.Length == 0)
                SoundSources = ChildrenOf<SoundQueue>(GetNodeOrNull("../Graphics/Sounds"));
        }

        //Empty, never null: an actor with no Timers/Variables node (the spawnable
        //has no Variables) must still save state, and a null array crashed
        //SaveState every frame in netplay, so the match never synced.
        private static T[] ChildrenOf<T>(Node parent) where T : Node
        {
            if (parent == null) return System.Array.Empty<T>();
            var found = new System.Collections.Generic.List<T>();
            foreach (Node child in parent.GetChildren())
                if (child is T typed) found.Add(typed);
            return found.ToArray();
        }

        public void Initialize(SakugaActor owner)
        {
            ResolveArrays();
            _owner = owner;
            if (Health != null) Health.Initialize(_owner.Data);
            if (SuperGauge != null) SuperGauge.Initialize(_owner.Data);
            if (BurstGauge != null) BurstGauge.Initialize(_owner.Data);
            if (SuperArmor != null) SuperArmor.Initialize();
            if (Prorations != null) Prorations.Initialize(_owner.Data);
            if (Tracker != null) Tracker.Initialize(_owner);

            if (HasVariables())
            {
                for (int v = 0; v < Variables.Length; v++)
                    Variables[v].Initialize();
            }
        }

        public void Reset()
        {
            if (Health != null) Health.Reset();
            if (SuperGauge != null) SuperGauge.Reset();
            if (BurstGauge != null) BurstGauge.Reset();
            if (SuperArmor != null) SuperArmor.Initialize();
            if (Prorations != null) Prorations.Initialize(_owner.Data);
            if (Tracker != null) Tracker.Reset();

            if (HasTimers())
            {
                for (int t = 0; t < Timers.Length; t++)
                    Timers[t].Stop();
            }

            if (HasVariables())
            {
                for (int v = 0; v < Variables.Length; v++)
                {
                    if (!Variables[v].Reset) continue;

                    Variables[v].Initialize();
                }
            }
        }

        public void Tick()
        {
            if (Game.GameManager.Instance.Monitor.MatchState == MatchState.ROUND_RUNNING)
            {
                if (Health != null) Health.RecoverHealth();
                if (SuperGauge != null) SuperGauge.Tick();
                if (BurstGauge != null) BurstGauge.Tick();
            }
            UpdateProrations();
            UpdateVariables();
            UpdateTimers();
            if (Tracker != null) Tracker.UpdateFrameData();
        }

        public void Clear(bool keepComboScaling = false)
        {
            //The counter belongs to the attacker now, and Clear runs on the attacker every tick
            //their state is below BLOCKING, so resetting it here unconditionally zeroed the
            //combo the tick after it landed. It only resets once the opponent is no longer
            //caught, the same condition that already guarded the scaling.
            if (Tracker != null && !keepComboScaling) Tracker.Reset();
            if (Health != null) Health.UpdateLostHealth();
            //The combo scaling belongs to the combo, not to this fighter's state: an attacker who
            //lands, or who is knocked down, mid-combo used to reset the scaling and the rest of
            //the combo landed at full damage.
            if (Prorations != null && !keepComboScaling) Prorations.ResetProrations();
        }

        public void TakeDamage(int damage, int superGaugeGain, bool isKilingBlow)
        {
            if (Health != null)
            {
                if (!isKilingBlow && Health.CurrentValue - damage <= 1)
                    Health.SetHealth(1);
                else
                    Health.RemoveHealth(damage);
            }
            if (SuperGauge != null)
                SuperGauge.AddSuperGauge(superGaugeGain);
            
            ChangeVariablesBehavior(CustomVariableBehaviorTarget.ON_DAMAGE);
        }

        public void HitConfirm(int superGaugeGain)
        {
            if (SuperGauge != null)
                SuperGauge.AddSuperGauge(superGaugeGain);
            
            ChangeVariablesBehavior(CustomVariableBehaviorTarget.ON_HIT);
        }

        public int CalculateProrations(int damage, int attack, int defense, ushort damageScalingLoss)
        {
            int finalDamage = damage;
            if (Prorations != null)
                finalDamage = Prorations.CalculateCompleteDamage(damage, attack, defense, damageScalingLoss);
            
            return finalDamage;
        }

        public void ArmorDamage(int damage, int healthDamage, bool isKilingBlow)
        {
            SuperArmor.RemoveArmor(damage);
            //An armoured hit is still a hit, so it follows the same rule as TakeDamage: it cannot
            //finish the fighter unless the attack is a killing blow. It used to take the health
            //straight off, so armour could be knocked out by a hit that was never meant to kill.
            int before = Health.CurrentValue;
            if (!isKilingBlow && before - healthDamage <= 1)
                Health.SetHealth(1);
            else
                Health.RemoveHealth(healthDamage);
            Health.SetRecoveryHealth(before - Health.CurrentValue);
        }

        public FrameTimer GetTimer(int index)
        {
            if (Timers == null || index < 0 || index >= Timers.Length) return null;
            return Timers[index];
        }
        public FrameTimer GetTimer(string name)
        {
            if (Timers == null) return null;
            for (int i = 0; i < Timers.Length; i++)
            {
                if (Timers[i] != null && Timers[i].Name == name)
                    return Timers[i];
            }

            return null;
        }

        public CustomVariable GetVariable(int index) => Variables == null || index < 0 || index >= Variables.Length ? null : Variables[index];
        public CustomVariable GetVariable(string name)
        {
            if (Variables == null) return null;
            for (int i = 0; i < Variables.Length; i++)
            {
                if (Variables[i].Name == name)
                    return Variables[i];
            }

            return null;
        }

        public void UpdateTimers()
        {
            if (!HasTimers()) return;

            for (int t = 0; t < Timers.Length; t++)
            {
                FrameTimer timer = Timers[t];
                if (timer.Manual) continue;

                timer.Run();
            }
        }

        public void UpdateVariables()
        {
            if (!HasVariables()) return;

            for (int v = 0; v < Variables.Length; v++)
            {
                switch (Variables[v].CurrentMode)
                {
                    case CustomVariableMode.IDLE:
                        break;
                    case CustomVariableMode.INCREASE:
                        Variables[v].Add(Variables[v].CurrentFactor);
                        break;
                    case CustomVariableMode.DECREASE:
                        Variables[v].Subtract(Variables[v].CurrentFactor);
                        break;
                }
            }
        }

        public void UpdateProrations()
        {
            if (Prorations == null) return;

            Prorations.UpdateDamageScaling(_owner.Body != null && _owner.Body.IsOnWall);
        }

        public void ChangeVariablesBehavior(CustomVariableBehaviorTarget CompareTarget)
        {
            if (!HasVariables()) return;

            for (int v = 0; v < Variables.Length; v++)
                Variables[v].ChangeBehavior(CompareTarget);
        }

        public void SetVariables(CustomVariableChange[] ChangeConditions)
        {
            if (ChangeConditions == null || ChangeConditions.Length <= 0) return;
            
            foreach (CustomVariableChange condition in ChangeConditions)
            {
                CustomVariable variable = null;
                if (condition.ByIndex >= 0)
                    variable = GetVariable(condition.ByIndex);
                else if (condition.ByName != "")
                    variable = GetVariable(condition.ByName);

                if (variable == null) return;
                
                variable.ChangeVariable(condition);
            }
        }

        public bool CompareVariables(CustomVariableCondition[] CompareConditions)
        {
            if (CompareConditions == null || CompareConditions.Length <= 0) return true;
            foreach (CustomVariableCondition condition in CompareConditions)
            {
                CustomVariable variable = null;
                if (condition.ByIndex >= 0)
                    variable = GetVariable(condition.ByIndex);
                else if (condition.ByName != "")
                    variable = GetVariable(condition.ByName);
                
                if (!variable.CompareVariable(condition)) return false;
            }
            return true;
        }


        public void PlaySound(int soundChannel, AudioStream sound)
        {
            if (!HasSounds()) return;

            SoundSources[soundChannel].QueueSound(sound);
        }

        public bool HasTimers() => Timers != null && Timers.Length > 0;
        public bool HasVariables() => Variables != null && Variables.Length > 0;
        public bool HasSounds() => SoundSources != null && SoundSources.Length > 0;
    }
}