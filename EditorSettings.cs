namespace FrostEngine
{
    public class EditorSettings
    {
        public bool ShowConsoleLog { get; set; } = false;
        public float CameraFov { get; set; } = 60.0f;
        public float CameraSpeed { get; set; } = 0.25f;

        // Keybind values stored as integers for clean JSON translation
        public int KeyTranslate { get; set; } = (int)Raylib_cs.KeyboardKey.W;
        public int KeyRotate { get; set; } = (int)Raylib_cs.KeyboardKey.E;
        public int KeyScale { get; set; } = (int)Raylib_cs.KeyboardKey.R;
        public int KeyFocus { get; set; } = (int)Raylib_cs.KeyboardKey.F;
        public int KeyDelete { get; set; } = (int)Raylib_cs.KeyboardKey.Delete;
    }
}
