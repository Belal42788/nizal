using Godot;
using SakugaEngine.Resources;

namespace SakugaEngine.UI
{
	public partial class MainMenuManager : Node
	{
		[Export] public MatchSettings matchSettings;
		
		[Export] public MainMenu mainMenu;
		[Export] public InputSelectMenu inputMenu;
		[Export] public MatchSettingsMenu matchMenu;


		//Android back on the menu screens steps up one level, the same as the
		//on-screen BACK button, instead of closing the app.
		public override void _Notification(int what)
		{
			if ((long)what != NotificationWMGoBackRequest) return;
			if (matchMenu != null && matchMenu.Visible) { matchMenu._OnBackButtonPressed(); return; }
			if (inputMenu != null && inputMenu.Visible) { inputMenu._onButton_Back_Pressed(); return; }
		}

		// Called when the node enters the scene tree for the first time.
		public override void _Ready()
		{
		}

		// Called every frame. 'delta' is the elapsed time since the previous frame.
		public override void _Process(double delta)
		{
		}
	}
}
