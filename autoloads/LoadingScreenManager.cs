using Godot;
using Godot.Collections;
using SakugaEngine.Resources;

public partial class LoadingScreenManager : Node
{
    public static LoadingScreenManager Instance;

    private Control LoadingScreenSimple;
    private Control LoadingScreenMatchStart;

    private string SimpleDir = "res://Scenes/Loading Screens/LoadingScreen_Simple.tscn";
    private string MatchDir = "res://Scenes/Loading Screens/LoadingScreen_Match.tscn";

    private string currentLoadingScene;

    //The match scene is in the loader's cache after the first match, so the second VS screen was
    //told "loaded" on the same frame it was shown and never drawn. It gets a floor now: the screen
    //stays up for this long whatever the loader says, so it shows before every match, not the first.
    private const double MatchScreenMinSeconds = 1.6;
    private ulong _matchScreenShownAt;
    private bool _matchScreenActive;

    public override void _Ready()
    {
        Instance = this;

        //The autoload is a scene that already carries both screens, so instantiating two more put a
        //second, older copy of each on screen: the fitted text and the unfitted text drew over each
        //other, which is what made the names collide. Use what the scene brought, and only build a
        //pair when it brought nothing.
        LoadingScreenSimple = GetNodeOrNull<Control>("LoadingScreenSimple");
        LoadingScreenMatchStart = GetNodeOrNull<Control>("LoadingScreenMatch");
        if (LoadingScreenSimple == null)
        {
            LoadingScreenSimple = GD.Load<PackedScene>(SimpleDir).Instantiate() as Control;
            AddChild(LoadingScreenSimple);
        }
        if (LoadingScreenMatchStart == null)
        {
            LoadingScreenMatchStart = GD.Load<PackedScene>(MatchDir).Instantiate() as Control;
            AddChild(LoadingScreenMatchStart);
        }
        LoadingScreenSimple.Visible = false;
        LoadingScreenMatchStart.Visible = false;
    }

    public override void _Process(double delta)
    {
        if (!LoadingScreenSimple.Visible && !LoadingScreenMatchStart.Visible) return;
        base._Process(delta);

        //Array progress = new Array();

        var status = ResourceLoader.LoadThreadedGetStatus(currentLoadingScene);
        //var progressValue = (float)progress[0] * 100;

        switch (status)
        {
            case ResourceLoader.ThreadLoadStatus.InProgress:
                break;
            case ResourceLoader.ThreadLoadStatus.Failed:
                break;
            case ResourceLoader.ThreadLoadStatus.InvalidResource:
                break;
            case ResourceLoader.ThreadLoadStatus.Loaded:
                if (_matchScreenActive
                    && (Time.GetTicksMsec() - _matchScreenShownAt) < MatchScreenMinSeconds * 1000.0)
                    break;
                SceneLoaded();
                break;
        }
    }

    public void LoadScene(string nextScene)
    {
        currentLoadingScene = nextScene;
        ResourceLoader.LoadThreadedRequest(currentLoadingScene);
        LoadingScreenSimple.SetDeferred(Control.PropertyName.Visible, true);
    }

    public void LoadMatch(string nextScene, FighterProfile player1Profile, FighterProfile player2Profile)
    {
        currentLoadingScene = nextScene;
        ResourceLoader.LoadThreadedRequest(currentLoadingScene);
        CallDeferred("MatchSceneSetup", player1Profile, player2Profile);
        _matchScreenActive = true;
        _matchScreenShownAt = Time.GetTicksMsec();
        LoadingScreenMatchStart.SetDeferred(Control.PropertyName.Visible, true);
    }

    public void SceneLoaded()
    {
        //ResourceLoader.LoadThreadedGet(currentLoadingScene).NativeInstance;
        GetTree().ChangeSceneToFile(currentLoadingScene);
        GD.Print($"Scene {currentLoadingScene} loaded successfully!");
        LoadingScreenSimple.Visible = false;
        LoadingScreenMatchStart.Visible = false;
        _matchScreenActive = false;
    }

    private void MatchSceneSetup(FighterProfile player1Profile, FighterProfile player2Profile)
    {
        LoadingScreenMatchStart.GetNode<TextureRect>("P1SelectedRender").Texture = player1Profile.Render;
        LoadingScreenMatchStart.GetNode<TextureRect>("P2SelectedRender").Texture = player2Profile.Render;
        LoadingScreenMatchStart.GetNode<Label>("P1SelectedName").Text = player1Profile.FighterName;
        LoadingScreenMatchStart.GetNode<Label>("P2SelectedName").Text = player2Profile.FighterName;
    }
}
