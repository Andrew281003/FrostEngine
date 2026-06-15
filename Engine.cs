using Raylib_cs;
using rlImGui_cs;
using System.Numerics;
using System.Text.Json;

namespace FrostEngine
{
    public class Engine
    {
        public static Engine Instance { get; private set; } = null!;

        public Scene CurrentScene { get; set; } = new Scene();
        public string ProjectFolder { get; set; } = "C:/FrostEngineProjects";

        public Engine()
        {
            Instance = this;
        }

        public void Run()
        {
            // Define the flat Program Files system directory path matching Editor.cs
            string programFilesFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "FrostEngine");
            string globalSettingsPath = Path.Combine(programFilesFolder, "settings.json");

            // Look for settings inside C:\Program Files\FrostEngine
            if (File.Exists(globalSettingsPath))
            {
                try
                {
                    string json = File.ReadAllText(globalSettingsPath);
                    using (JsonDocument doc = JsonDocument.Parse(json))
                    {
                        if (doc.RootElement.TryGetProperty("ProjectPath", out JsonElement projectPathElem))
                        {
                            string? path = projectPathElem.GetString();
                            if (!string.IsNullOrWhiteSpace(path))
                            {
                                ProjectFolder = path;
                            }
                        }
                    }
                }
                catch
                {
                    /* Fallback to default path if configuration file is corrupted */
                }
            }

            // Create the assets directory inside ProjectFolder if it doesn't exist
            try
            {
                string assetsPath = Path.Combine(ProjectFolder, "assets");
                if (!Directory.Exists(assetsPath))
                {
                    Directory.CreateDirectory(assetsPath);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to create assets directory: {ex.Message}");
            }

            Raylib.SetConfigFlags(ConfigFlags.ResizableWindow);
            Raylib.InitWindow(1280, 720, "FrostEngine");
            Raylib.SetTargetFPS(240);

            // Initialize the Blinn-Phong lighting shader engine
            Lighting.Initialize();
            rlImGui.Setup(true);

            Editor editor = new Editor(this);
            Editor.Log($"FrostEngine runtime active. Workspace path: {ProjectFolder}");

            while (!Raylib.WindowShouldClose())
            {
                // Core loop updates
                editor.Update();

                // Route point lights to the active shader pipeline
                foreach (var entity in CurrentScene.GetEntities())
                {
                    var light = entity.GetComponent<PointLightComponent>();
                    if (light != null)
                    {
                        // Pass light properties to your Lighting management system
                        // Lighting.RegisterPointLight(entity.Transform.Position, light.Color, light.Intensity, light.Range);
                    }
                }

                // Update custom Blinn-Phong shader with the current Editor Camera values
                Lighting.Update(editor.EditorCamera);

                // Begin 3D rendering pass
                Raylib.BeginDrawing();
                Raylib.ClearBackground(Lighting.SkyColor);

                editor.Begin3D();
                CurrentScene.Draw();
                editor.End3D();

                // Begin ImGui UI pass
                rlImGui.Begin();
                editor.DrawUI();
                rlImGui.End();

                Raylib.EndDrawing();
            }

            rlImGui.Shutdown();
            Raylib.CloseWindow();
        }
    }
}