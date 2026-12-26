namespace NO_Tactitools.Controls;

// Where the menus of the game have their Back, Close or Cancel button. No Unity here: tests/EscMenusCheck compares it with the game.
public static class EscMenuPaths {
    public const string MainCanvas = "/MainCanvas";
    const string MissionCanvas = "/SceneEssentials/Canvas";
    const string Settings = "/SettingsMenu(Clone)", Workshop = MainCanvas + "/OverlayMenuLayer/WorkshopMenu(Clone)";

    public const string ControlMapper = "/Rewired(Clone)/ControlMapper/Canvas/MainPageGroup/MainContent/MainContentInner/WindowButtonGroup/DoneButton";
    public const string AircraftSelection = MissionCanvas + "/GameplayUICanvas/SelectionMenu(Clone)";

    // While one of these is open, the mod leaves Esc alone: loading screens and the mission editor.
    public static readonly string[] HandsOff = {
        "/LoadingScreen(Clone)",
        MainCanvas + "/FirstLoadOverlay",
        MainCanvas + "/FileMenu",
        MainCanvas + "/LoadingMissionEditor",
    };

    // From the menu on top to the one at the bottom. The first open one gets Esc; a disabled button passes it on.
    // A path that is not a button is a window that stays open and blocks the ones below.
    public static readonly string[] TopDown = {
        "/LobbyPasswordPrompt(Clone)/modal-window/Panel/button-danger-close",
        "/InviteJoinModalCanvas(Clone)/Join Lobby Overlay/Accept Invite modal/Panel/footer/button-subtle",
        "/JoinLobbyOverlayCanvas(Clone)/Join Lobby Overlay/Join in progress modal/Panel/footer/button-danger",
        ControlMapper,
        "/TobiiSettingsPanel(Clone)/Canvas/MenuItems/Buttons/SaveAndCloseButton",
        // main menu
        MainCanvas + "/DisconnectNotification",
        MainCanvas + "/ConfirmLeave/Cancel",
        MainCanvas + "/SteamConnectionFail",
        MainCanvas + "/OverlayMenuLayer" + Settings + "/RestartRequiredPopUp",
        MainCanvas + "/OverlayMenuLayer" + Settings + "/LeftPanel/MenuExit_Button",
        Workshop + "/Error Popup",
        Workshop + "/Panel/Main Panel/Upload panel/Navigation/BackButton",
        Workshop + "/Panel/Main Panel/Upload panel/Page (4)", // uploading, its Back is disabled
        Workshop + "/Panel/Button Panel/Bottom group/BacktoListButton",
        Workshop + "/Panel/Button Panel/Bottom group/MenuExit_Button",
        MainCanvas + "/EngineUpdatePanel/CloseButton",
        MainCanvas + "/InputSystemUpdatePanel/CloseButton",
        MainCanvas + "/ControlChangesPanel/CloseButton",
        MainCanvas + "/RoadmapPanel/CloseButton",
        MainCanvas + "/ChangelogPanel/CloseButton",
        // mission selection (single player and multiplayer), multiplayer
        MainCanvas + "/Mission Picker/Mission Customize/Holder/Box/Footer/Close Customize Button",
        MainCanvas + "/Mission Picker/FailedOverlay/Panel/Row/Button",
        MainCanvas + "/Mission Picker/MenuExit_Button",
        MainCanvas + "/Create Lobby/Panel/modal-creating lobby",
        MainCanvas + "/Create Lobby/Panel/button-danger-close",
        MainCanvas + "/Lobby Modal/Panel/button-danger-close",
        MainCanvas + "/Lobby Panel/Right/Buttons/Menu menu",
        // encyclopedia
        MainCanvas + "/LeftPanel/MenuExit_Button",
        // mission
        MissionCanvas + "/MenuCanvas" + Settings + "/RestartRequiredPopUp",
        MissionCanvas + "/MenuCanvas" + Settings + "/LeftPanel/MenuExit_Button",
        MissionCanvas + "/MenuCanvas/Leaderboard/QuitMissionConformPanel/Panel/CancelButton",
        AircraftSelection + "/ContributePanel/ContributeFunds/CancelButton",
        AircraftSelection + "/ContributePanel/ContributeConvoy/CancelButton",
        AircraftSelection + "/ContributePanel/ContributeAirframe/CancelButton",
        AircraftSelection + "/ContributePanel/OptionsContainer/CancelButton",
    };
}
