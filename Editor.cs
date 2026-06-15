using ImGuiNET;
using Raylib_cs;
using System.Numerics;
using System.Text.Json;

namespace FrostEngine
{
    // Icon font definitions mapped cleanly to match FontAwesome 7 Solid
    public static class Icons
    {
        public const string Play = "\uf04b";
        public const string Stop = "\uf04d";
        public const string Build = "\uf0ad";
        public const string Save = "\uf0c7";
        public const string Folder = "\uf07b";
        public const string Cube = "\uf1b2";
        public const string Trash = "\uf1f8";
        public const string Settings = "\uf013";
        public const string Box = "\uf466";
        public const string Search = "\uf002";
        public const string Terminal = "\uf120";
    }

    public class Editor
    {
        // Rebindable Input Preferences 🎹
        private KeyboardKey keyTranslate = KeyboardKey.W;
        private KeyboardKey keyRotate = KeyboardKey.E;
        private KeyboardKey keyScale = KeyboardKey.R;
        private KeyboardKey keyFocus = KeyboardKey.F;
        private KeyboardKey keyDelete = KeyboardKey.Delete;

        private Engine engine;
        private Entity? selectedEntity;
        public bool IsPlaying { get; private set; } = false;

        // Your existing private field:
        private Camera3D editorCamera;

        // FIX: Add this public property accessor right here!
        public Camera3D EditorCamera => editorCamera;

        private bool isDragging = false;
        private bool showSettingsWindow = false;
        private bool showConsoleLog = false; // Optional layout toggle
        private bool isLooking = false;
        private Vector2 savedMousePos;
        private bool themeSet = false;
        private string saveSceneName = "my_scene.json";

        private enum GizmoAxis { None, X, Y, Z }
        private GizmoAxis activeAxis = GizmoAxis.None;

        // Gizmo structural mode properties to track multi-hotkey transforms
        private enum GizmoMode { Translate, Rotate, Scale }
        private GizmoMode currentGizmoMode = GizmoMode.Translate;

        private Vector3 gizmoOffset = Vector3.Zero;
        private Vector3 originalTransformValue = Vector3.Zero;

        // Exactly one clean layout tracking pair for workspace customization wizard
        private string wizardPathInput = "C:/FrostEngineProjects";
        private string wizardNameInput = "Developer";
        private string errorMessage = "";
        private float cameraSpeed = 0.2f; // Pinned flight slider property controls

        // Entity duplication template variable container
        private Entity? copiedEntity = null;

        // Custom Embedded Console Log Storage
        private static List<string> logMessages = new List<string> { "FrostEngine initialized successfully." };

        public static void Log(string message)
        {
            logMessages.Add($"[{DateTime.Now.ToString("HH:mm:ss")}] {message}");
        }

        private void SetupUnityTheme()
        {
            var style = ImGui.GetStyle();
            style.WindowRounding = 4.0f;
            style.FrameRounding = 3.0f;
            style.GrabRounding = 3.0f;
            style.PopupRounding = 4.0f;
            style.WindowPadding = new Vector2(8, 8);
            style.FramePadding = new Vector2(4, 3);
            style.ItemSpacing = new Vector2(8, 4);

            var colors = style.Colors;
            colors[(int)ImGuiCol.Text] = new Vector4(0.85f, 0.85f, 0.85f, 1.00f);
            colors[(int)ImGuiCol.WindowBg] = new Vector4(0.22f, 0.22f, 0.22f, 1.00f);
            colors[(int)ImGuiCol.ChildBg] = new Vector4(0.20f, 0.20f, 0.20f, 1.00f);
            colors[(int)ImGuiCol.PopupBg] = new Vector4(0.16f, 0.16f, 0.16f, 1.00f);
            colors[(int)ImGuiCol.Border] = new Vector4(0.14f, 0.14f, 0.14f, 1.00f);
            colors[(int)ImGuiCol.FrameBg] = new Vector4(0.16f, 0.16f, 0.16f, 1.00f);
            colors[(int)ImGuiCol.FrameBgHovered] = new Vector4(0.28f, 0.28f, 0.28f, 1.00f);
            colors[(int)ImGuiCol.FrameBgActive] = new Vector4(0.35f, 0.35f, 0.35f, 1.00f);
            colors[(int)ImGuiCol.TitleBg] = new Vector4(0.18f, 0.18f, 0.18f, 1.00f);
            colors[(int)ImGuiCol.TitleBgActive] = new Vector4(0.22f, 0.22f, 0.22f, 1.00f);
            colors[(int)ImGuiCol.MenuBarBg] = new Vector4(0.18f, 0.18f, 0.18f, 1.00f);
            colors[(int)ImGuiCol.Button] = new Vector4(0.30f, 0.30f, 0.30f, 1.00f);
            colors[(int)ImGuiCol.ButtonHovered] = new Vector4(0.38f, 0.38f, 0.38f, 1.00f);
            colors[(int)ImGuiCol.ButtonActive] = new Vector4(0.22f, 0.50f, 0.80f, 1.00f);
            colors[(int)ImGuiCol.Header] = new Vector4(0.28f, 0.28f, 0.28f, 1.00f);
            colors[(int)ImGuiCol.HeaderHovered] = new Vector4(0.38f, 0.38f, 0.38f, 1.00f);
            colors[(int)ImGuiCol.HeaderActive] = new Vector4(0.22f, 0.50f, 0.80f, 1.00f);
            colors[(int)ImGuiCol.CheckMark] = new Vector4(0.22f, 0.50f, 0.80f, 1.00f);
            colors[(int)ImGuiCol.SliderGrab] = new Vector4(0.38f, 0.38f, 0.38f, 1.00f);
            colors[(int)ImGuiCol.SliderGrabActive] = new Vector4(0.22f, 0.50f, 0.80f, 1.00f);

            themeSet = true;
        }

        public void Update()
        {
            if (!IsPlaying)
            {
                Vector3 movement = Vector3.Zero;
                Vector3 rotation = Vector3.Zero;
                float zoom = Raylib.GetMouseWheelMove() * -2.0f;

                if (Raylib.IsMouseButtonPressed(MouseButton.Right) && !ImGui.GetIO().WantCaptureMouse && Raylib.IsWindowFocused())
                {
                    isLooking = true;
                    savedMousePos = Raylib.GetMousePosition();
                    Raylib.DisableCursor();
                }

                if (isLooking)
                {
                    if (Raylib.IsMouseButtonDown(MouseButton.Right) && Raylib.IsWindowFocused())
                    {
                        Vector2 delta = Raylib.GetMouseDelta();
                        rotation.X = delta.X * 0.1f;
                        rotation.Y = delta.Y * 0.1f;

                        float speed = cameraSpeed;
                        if (Raylib.IsKeyDown(KeyboardKey.LeftShift)) speed = cameraSpeed * 3.0f;

                        if (Raylib.IsKeyDown(KeyboardKey.W)) movement.X = speed;
                        if (Raylib.IsKeyDown(KeyboardKey.S)) movement.X = -speed;
                        if (Raylib.IsKeyDown(KeyboardKey.D)) movement.Y = speed;
                        if (Raylib.IsKeyDown(KeyboardKey.A)) movement.Y = -speed;
                        if (Raylib.IsKeyDown(KeyboardKey.E)) movement.Z = speed;
                        if (Raylib.IsKeyDown(KeyboardKey.Q)) movement.Z = -speed;
                    }
                    else
                    {
                        isLooking = false;
                        Raylib.EnableCursor();
                        Raylib.SetMousePosition((int)savedMousePos.X, (int)savedMousePos.Y);
                    }
                }
                else
                {
                    // GLOBAL SAFETY DRAG LOCK RESET: Clears state the millisecond cursor unclicks
                    if (!Raylib.IsMouseButtonDown(MouseButton.Left))
                    {
                        isDragging = false;
                        activeAxis = GizmoAxis.None;
                    }

                    if (!ImGui.GetIO().WantCaptureMouse)
                    {
                        Ray ray = Raylib.GetScreenToWorldRay(Raylib.GetMousePosition(), editorCamera);

                        if (Raylib.IsMouseButtonPressed(MouseButton.Left))
                        {
                            bool hitGizmo = false;
                            if (selectedEntity != null)
                            {
                                Vector3 pos = selectedEntity.Transform.Position;

                                BoundingBox boxX = new BoundingBox(pos + new Vector3(0.1f, -0.1f, -0.1f), pos + new Vector3(2.5f, 0.1f, 0.1f));
                                BoundingBox boxY = new BoundingBox(pos + new Vector3(-0.1f, 0.1f, -0.1f), pos + new Vector3(0.1f, 2.5f, 0.1f));
                                BoundingBox boxZ = new BoundingBox(pos + new Vector3(-0.1f, -0.1f, 0.1f), pos + new Vector3(0.1f, 0.1f, 2.5f));

                                RayCollision colX = Raylib.GetRayCollisionBox(ray, boxX);
                                RayCollision colY = Raylib.GetRayCollisionBox(ray, boxY);
                                RayCollision colZ = Raylib.GetRayCollisionBox(ray, boxZ);

                                if (colX.Hit || colY.Hit || colZ.Hit)
                                {
                                    isDragging = true;
                                    hitGizmo = true;

                                    // FIX: Respect the persistent gizmo mode selected via hotkeys! 📐
                                    if (currentGizmoMode == GizmoMode.Scale)
                                    {
                                        originalTransformValue = selectedEntity.Transform.Scale;
                                    }
                                    else if (currentGizmoMode == GizmoMode.Rotate)
                                    {
                                        originalTransformValue = selectedEntity.Transform.Rotation;
                                    }
                                    else
                                    {
                                        currentGizmoMode = GizmoMode.Translate; // Default fallback
                                        originalTransformValue = selectedEntity.Transform.Position;
                                    }

                                    // Map grab delta collision vectors safely to stop warping displacements
                                    if (colX.Hit) { activeAxis = GizmoAxis.X; gizmoOffset = colX.Point; }
                                    else if (colY.Hit) { activeAxis = GizmoAxis.Y; gizmoOffset = colY.Point; }
                                    else if (colZ.Hit) { activeAxis = GizmoAxis.Z; gizmoOffset = colZ.Point; }
                                }
                            }

                            if (!hitGizmo)
                            {
                                Entity? closestEntity = null;
                                float closestDist = float.MaxValue;
                                foreach (var entity in engine.CurrentScene.GetEntities())
                                {
                                    Vector3 halfScale = entity.Transform.Scale * 0.5f;
                                    BoundingBox box = new BoundingBox(entity.Transform.Position - halfScale, entity.Transform.Position + halfScale);
                                    RayCollision col = Raylib.GetRayCollisionBox(ray, box);
                                    if (col.Hit && col.Distance < closestDist)
                                    {
                                        closestDist = col.Distance;
                                        closestEntity = entity;
                                    }
                                }
                                selectedEntity = closestEntity;
                            }
                        }
                    }

                    // Handles active transformations mapping matching active selections
                    if (isDragging && selectedEntity != null && activeAxis != GizmoAxis.None)
                    {
                        Ray ray = Raylib.GetScreenToWorldRay(Raylib.GetMousePosition(), editorCamera);
                        float t = 0;
                        Vector3 hitPoint = Vector3.Zero;

                        if (activeAxis == GizmoAxis.X || activeAxis == GizmoAxis.Z)
                        {
                            if (MathF.Abs(ray.Direction.Y) > 0.0001f)
                            {
                                t = (originalTransformValue.Y - ray.Position.Y) / ray.Direction.Y;
                                if (currentGizmoMode == GizmoMode.Translate) t = (selectedEntity.Transform.Position.Y - ray.Position.Y) / ray.Direction.Y;
                                hitPoint = ray.Position + ray.Direction * t;
                            }
                        }
                        else if (activeAxis == GizmoAxis.Y)
                        {
                            if (MathF.Abs(ray.Direction.Z) > 0.0001f)
                            {
                                t = (selectedEntity.Transform.Position.Z - ray.Position.Z) / ray.Direction.Z;
                                hitPoint = ray.Position + ray.Direction * t;
                            }
                        }

                        Vector3 deltaMove = hitPoint - gizmoOffset;

                        if (currentGizmoMode == GizmoMode.Translate)
                        {
                            if (activeAxis == GizmoAxis.X) selectedEntity.Transform.Position.X = originalTransformValue.X + deltaMove.X;
                            if (activeAxis == GizmoAxis.Y) selectedEntity.Transform.Position.Y = originalTransformValue.Y + deltaMove.Y;
                            if (activeAxis == GizmoAxis.Z) selectedEntity.Transform.Position.Z = originalTransformValue.Z + deltaMove.Z;
                        }
                        else if (currentGizmoMode == GizmoMode.Scale)
                        {
                            float scaleDelta = (activeAxis == GizmoAxis.X) ? deltaMove.X : (activeAxis == GizmoAxis.Y ? deltaMove.Y : deltaMove.Z);
                            if (activeAxis == GizmoAxis.X) selectedEntity.Transform.Scale.X = MathF.Max(0.01f, originalTransformValue.X + scaleDelta);
                            if (activeAxis == GizmoAxis.Y) selectedEntity.Transform.Scale.Y = MathF.Max(0.01f, originalTransformValue.Y + scaleDelta);
                            if (activeAxis == GizmoAxis.Z) selectedEntity.Transform.Scale.Z = MathF.Max(0.01f, originalTransformValue.Z + scaleDelta);
                        }
                        else if (currentGizmoMode == GizmoMode.Rotate)
                        {
                            float rotationDelta = ((activeAxis == GizmoAxis.X) ? deltaMove.X : (activeAxis == GizmoAxis.Y ? deltaMove.Y : deltaMove.Z)) * 45.0f;
                            if (activeAxis == GizmoAxis.X) selectedEntity.Transform.Rotation.X = originalTransformValue.X + rotationDelta;
                            if (activeAxis == GizmoAxis.Y) selectedEntity.Transform.Rotation.Y = originalTransformValue.Y + rotationDelta;
                            if (activeAxis == GizmoAxis.Z) selectedEntity.Transform.Rotation.Z = originalTransformValue.Z + rotationDelta;
                        }
                    }

                    // KEYBOARD HOTKEY SHORTCUT & UX SUBSYSTEM 🎹
                    if (!ImGui.GetIO().WantCaptureKeyboard && Raylib.IsWindowFocused())
                    {
                        // --- GIZMO MODE SELECTION HOTKEYS ---
                        if (Raylib.IsKeyPressed(keyTranslate))
                        {
                            currentGizmoMode = GizmoMode.Translate;
                            Log("Gizmo Mode: Translate 🗺️");
                        }
                        if (Raylib.IsKeyPressed(keyRotate))
                        {
                            currentGizmoMode = GizmoMode.Rotate;
                            Log("Gizmo Mode: Rotate 🔄");
                        }
                        if (Raylib.IsKeyPressed(keyScale))
                        {
                            currentGizmoMode = GizmoMode.Scale;
                            Log("Gizmo Mode: Scale 📐");
                        }

                        // --- QUICK CAMERA FOCUS ---
                        if (Raylib.IsKeyPressed(keyFocus) && selectedEntity != null)
                        {
                            editorCamera.Target = selectedEntity.Transform.Position;
                            editorCamera.Position = selectedEntity.Transform.Position - new Vector3(4, -4, 4);
                            Log($"Focused camera on entity: '{selectedEntity.Name}' 🔍");
                        }

                        // --- QUICK DELETE OBJECT ---
                        if (Raylib.IsKeyPressed(keyDelete) && selectedEntity != null)
                        {
                            Log($"Removed Entity: '{selectedEntity.Name}' 🗑️");
                            engine.CurrentScene.RemoveEntity(selectedEntity);
                            selectedEntity = null;
                        }

                        // --- DUPLICATION COMMANDS ---
                        if (Raylib.IsKeyDown(KeyboardKey.LeftControl) && Raylib.IsKeyPressed(KeyboardKey.C))
                        {
                            if (selectedEntity != null)
                            {
                                copiedEntity = selectedEntity;
                                Log($"Copied object template: '{copiedEntity.Name}' 📋");
                            }
                        }

                        if (Raylib.IsKeyDown(KeyboardKey.LeftControl) && Raylib.IsKeyPressed(KeyboardKey.V))
                        {
                            if (copiedEntity != null)
                            {
                                PasteCopiedEntity();
                            }
                        }
                    }
                }

                Raylib.UpdateCameraPro(ref editorCamera, movement, rotation, zoom);
            }
        }

        private void PasteCopiedEntity()
        {
            if (copiedEntity == null) return;

            string baseName = copiedEntity.Name;
            int trailingUnderscoreIdx = baseName.LastIndexOf('_');
            if (trailingUnderscoreIdx != -1 && int.TryParse(baseName.Substring(trailingUnderscoreIdx + 1), out _))
            {
                baseName = baseName.Substring(0, trailingUnderscoreIdx);
            }

            var activeEntities = engine.CurrentScene.GetEntities();
            int copyCount = 0;
            string targetNewName = baseName;

            while (activeEntities.Any(e => e.Name == targetNewName))
            {
                copyCount++;
                targetNewName = $"{baseName}_{copyCount}";
            }

            Entity duplicatedEntity = new Entity(targetNewName);
            duplicatedEntity.Transform.Position = copiedEntity.Transform.Position + new Vector3(0.5f, 0.0f, 0.5f);
            duplicatedEntity.Transform.Rotation = copiedEntity.Transform.Rotation;
            duplicatedEntity.Transform.Scale = copiedEntity.Transform.Scale;

            foreach (var component in copiedEntity.GetComponents())
            {
                if (component is TransformComponent) continue;

                if (component is MeshRendererComponent oldMesh)
                {
                    var newMesh = new MeshRendererComponent(oldMesh.Type);
                    newMesh.Tint = oldMesh.Tint;
                    newMesh.TexturePath = oldMesh.TexturePath;

                    // Force buffer refresh to safely bind spatial vertex parameters back into graphics RAM
                    newMesh.RefreshMesh();
                    duplicatedEntity.AddComponent(newMesh);
                }
                else if (component is ScriptComponent oldScript)
                {
                    var newScript = new ScriptComponent();
                    newScript.ScriptCode = oldScript.ScriptCode;
                    duplicatedEntity.AddComponent(newScript);
                }
            }

            engine.CurrentScene.AddEntity(duplicatedEntity);
            selectedEntity = duplicatedEntity;
            Log($"Pasted Duplicate Entity: '{duplicatedEntity.Name}'");
        }

        public void Begin3D()
        {
            Raylib.BeginMode3D(editorCamera);
            Lighting.Update(editorCamera);

            Rlgl.PushMatrix();
            Rlgl.Translatef((float)Math.Round(editorCamera.Position.X), 0, (float)Math.Round(editorCamera.Position.Z));
            Raylib.DrawGrid(100, 1.0f);
            Rlgl.PopMatrix();

            DrawGizmos();
        }

        public void End3D() { Raylib.EndMode3D(); }

        public void DrawGizmos()
        {
            if (selectedEntity != null && !IsPlaying)
            {
                Vector3 pos = selectedEntity.Transform.Position;
                float length = 2.0f;
                float radius = 0.12f;

                if (currentGizmoMode == GizmoMode.Translate)
                {
                    // --- TRANSLATE GIZMO (Arrows) 🗺️ ---
                    // X Axis - Red
                    Raylib.DrawLine3D(pos, pos + new Vector3(length, 0, 0), Color.Red);
                    Raylib.DrawCylinderEx(pos + new Vector3(length, 0, 0), pos + new Vector3(length + 0.4f, 0, 0), radius, 0.0f, 8, Color.Red);

                    // Y Axis - Green
                    Raylib.DrawLine3D(pos, pos + new Vector3(0, length, 0), Color.Green);
                    Raylib.DrawCylinderEx(pos + new Vector3(0, length, 0), pos + new Vector3(0, length + 0.4f, 0), radius, 0.0f, 8, Color.Green);

                    // Z Axis - Blue
                    Raylib.DrawLine3D(pos, pos + new Vector3(0, 0, length), Color.Blue);
                    Raylib.DrawCylinderEx(pos + new Vector3(0, 0, length), pos + new Vector3(0, 0, length + 0.4f), radius, 0.0f, 8, Color.Blue);
                }
                else if (currentGizmoMode == GizmoMode.Scale)
                {
                    // --- SCALE GIZMO (Lines with Cubes) 📐 ---
                    float boxSize = 0.22f;

                    // X Axis - Red
                    Raylib.DrawLine3D(pos, pos + new Vector3(length, 0, 0), Color.Red);
                    Raylib.DrawCube(pos + new Vector3(length, 0, 0), boxSize, boxSize, boxSize, Color.Red);

                    // Y Axis - Green
                    Raylib.DrawLine3D(pos, pos + new Vector3(0, length, 0), Color.Green);
                    Raylib.DrawCube(pos + new Vector3(0, length, 0), boxSize, boxSize, boxSize, Color.Green);

                    // Z Axis - Blue
                    Raylib.DrawLine3D(pos, pos + new Vector3(0, 0, length), Color.Blue);
                    Raylib.DrawCube(pos + new Vector3(0, 0, length), boxSize, boxSize, boxSize, Color.Blue);
                }
                else if (currentGizmoMode == GizmoMode.Rotate)
                {
                    // --- ROTATE GIZMO (Smooth Orthogonal Rings) 🔄 ---
                    int segments = 32;

                    // X-Ring (YZ Plane) - Red
                    for (int i = 0; i < segments; i++)
                    {
                        float angle1 = ((float)i / segments) * MathF.PI * 2;
                        float angle2 = ((float)(i + 1) / segments) * MathF.PI * 2;
                        Vector3 p1 = pos + new Vector3(0, MathF.Cos(angle1) * length, MathF.Sin(angle1) * length);
                        Vector3 p2 = pos + new Vector3(0, MathF.Cos(angle2) * length, MathF.Sin(angle2) * length);
                        Raylib.DrawLine3D(p1, p2, Color.Red);
                    }

                    // Y-Ring (XZ Plane) - Green
                    for (int i = 0; i < segments; i++)
                    {
                        float angle1 = ((float)i / segments) * MathF.PI * 2;
                        float angle2 = ((float)(i + 1) / segments) * MathF.PI * 2;
                        Vector3 p1 = pos + new Vector3(MathF.Cos(angle1) * length, 0, MathF.Sin(angle1) * length);
                        Vector3 p2 = pos + new Vector3(MathF.Cos(angle2) * length, 0, MathF.Sin(angle2) * length);
                        Raylib.DrawLine3D(p1, p2, Color.Green);
                    }

                    // Z-Ring (XY Plane) - Blue
                    for (int i = 0; i < segments; i++)
                    {
                        float angle1 = ((float)i / segments) * MathF.PI * 2;
                        float angle2 = ((float)(i + 1) / segments) * MathF.PI * 2;
                        Vector3 p1 = pos + new Vector3(MathF.Cos(angle1) * length, MathF.Sin(angle1) * length, 0);
                        Vector3 p2 = pos + new Vector3(MathF.Cos(angle2) * length, MathF.Sin(angle2) * length, 0);
                        Raylib.DrawLine3D(p1, p2, Color.Blue);
                    }
                }
            }
        }

        public void DrawUI()
        {
            if (!themeSet) SetupUnityTheme();

            string programFilesFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "FrostEngine");
            string globalSettingsPath = Path.Combine(programFilesFolder, "settings.json");

            if (!File.Exists(globalSettingsPath))
            {
                DrawImGuiSetupWizard(programFilesFolder, globalSettingsPath);
                return;
            }

            DrawMainMenuBar();
            DrawToolbar();
            DrawHierarchy();
            DrawInspector();
            DrawProjectBrowser();
            if (showSettingsWindow) DrawSettingsWindow();
            if (showConsoleLog) DrawConsoleLogWindow();
            DrawCameraSpeedOverlay();
        }

        private void DrawImGuiSetupWizard(string targetFolder, string targetJsonPath)
        {
            ImGui.SetNextWindowPos(new Vector2(Raylib.GetScreenWidth() / 2f - 200, Raylib.GetScreenHeight() / 2f - 140), ImGuiCond.Always);
            ImGui.SetNextWindowSize(new Vector2(400, 280), ImGuiCond.Always);

            ImGui.Begin("FrostEngine Setup Wizard", ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoTitleBar);

            ImGui.TextColored(new Vector4(0.3f, 0.8f, 0.8f, 1.0f), "=========================================");
            ImGui.Text($"       {Icons.Box} WELCOME TO FROSTENGINE {Icons.Box}");
            ImGui.Text("         by Chill Lounge Entertainment");
            ImGui.TextColored(new Vector4(0.3f, 0.8f, 0.8f, 1.0f), "=========================================");
            ImGui.Spacing();

            ImGui.Text("User-Pickable Workspace Project Path:");
            ImGui.InputText("##PathInput", ref wizardPathInput, 500);
            ImGui.TextColored(new Vector4(0.5f, 0.5f, 0.5f, 1.0f), "Where scenes & assets will be stored.");
            ImGui.Spacing();

            ImGui.Text("Developer Profile Name:");
            ImGui.InputText("##NameInput", ref wizardNameInput, 100);
            ImGui.Spacing();

            if (!string.IsNullOrEmpty(errorMessage))
            {
                ImGui.TextColored(new Vector4(0.9f, 0.3f, 0.3f, 1.0f), errorMessage);
                ImGui.Spacing();
            }
            ImGui.Separator();
            ImGui.Spacing();

            if (ImGui.Button("Initialize Workspace & Start Engine", new Vector2(-1, 35)))
            {
                if (string.IsNullOrWhiteSpace(wizardPathInput)) wizardPathInput = "C:/FrostEngineProjects";
                if (string.IsNullOrWhiteSpace(wizardNameInput)) wizardNameInput = "Admin";

                try
                {
                    if (!Directory.Exists(wizardPathInput))
                    {
                        Directory.CreateDirectory(wizardPathInput);
                    }

                    if (!Directory.Exists(targetFolder))
                    {
                        Directory.CreateDirectory(targetFolder);
                    }

                    var configObject = new { ProjectPath = wizardPathInput, UserName = wizardNameInput };
                    string json = System.Text.Json.JsonSerializer.Serialize(configObject, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });

                    File.WriteAllText(targetJsonPath, json);

                    engine.ProjectFolder = wizardPathInput;
                    Log("Workspace loaded safely. Global config written directly to FrostEngine folder root.");
                }
                catch (UnauthorizedAccessException)
                {
                    errorMessage = "Error: Please run the engine once as Admin to install.";
                    Log("Permission error writing configuration block to protected System Root.");
                }
                catch (Exception ex)
                {
                    errorMessage = $"Error: {ex.Message}";
                    Log($"Error writing context initialization configuration: {ex.Message}");
                }
            }

            ImGui.End();
        }

        private void DrawMainMenuBar()
        {
            if (ImGui.BeginMainMenuBar())
            {
                if (ImGui.BeginMenu("File"))
                {
                    if (ImGui.MenuItem("New Scene"))
                    {
                        engine.CurrentScene = new Scene();
                        selectedEntity = null;
                        Log("Created a clean 3D scene blueprint.");
                    }
                    if (ImGui.MenuItem($"{Icons.Settings} Settings & Lighting")) showSettingsWindow = true;
                    if (ImGui.MenuItem("Exit")) Environment.Exit(0);
                    ImGui.EndMenu();
                }
                if (ImGui.BeginMenu("Objects"))
                {
                    // FIX: Calculate the forward direction vector of the editor camera
                    Vector3 camForward = Vector3.Normalize(editorCamera.Target - editorCamera.Position);
                    // Set spawn point exactly 3 units directly in front of the camera lens position
                    Vector3 spawnPos = editorCamera.Position + (camForward * 3.0f);

                    if (ImGui.MenuItem("Create Empty"))
                    {
                        var e = new Entity("New Entity");
                        e.Transform.Position = spawnPos;
                        engine.CurrentScene.AddEntity(e);
                        selectedEntity = e;
                        Log("Spawned Empty Entity in front of camera.");
                    }
                    if (ImGui.MenuItem("Create Cube"))
                    {
                        var e = new Entity("Cube");
                        e.Transform.Position = spawnPos;
                        e.AddComponent(new MeshRendererComponent(MeshType.Cube));
                        engine.CurrentScene.AddEntity(e);
                        selectedEntity = e;
                        Log("Spawned Core Cube Mesh in front of camera.");
                    }
                    if (ImGui.MenuItem("Create Sphere"))
                    {
                        var e = new Entity("Sphere");
                        e.Transform.Position = spawnPos;
                        e.AddComponent(new MeshRendererComponent(MeshType.Sphere));
                        engine.CurrentScene.AddEntity(e);
                        selectedEntity = e;
                        Log("Spawned High-Gloss Sphere Primitive in front of camera.");
                    }
                    if (ImGui.MenuItem("Create Cylinder"))
                    {
                        var e = new Entity("Cylinder");
                        e.Transform.Position = spawnPos;
                        e.AddComponent(new MeshRendererComponent(MeshType.Cylinder));
                        engine.CurrentScene.AddEntity(e);
                        selectedEntity = e;
                        Log("Spawned Cylinder Primitive in front of camera.");
                    }
                    if (ImGui.MenuItem("Create Cone"))
                    {
                        var e = new Entity("Cone");
                        e.Transform.Position = spawnPos;
                        e.AddComponent(new MeshRendererComponent(MeshType.Cone));
                        engine.CurrentScene.AddEntity(e);
                        selectedEntity = e;
                        Log("Spawned Cone Primitive in front of camera.");
                    }
                    ImGui.EndMenu();
                }
                ImGui.EndMainMenuBar();
            }
        }

        private void DrawToolbar()
        {
            ImGui.SetNextWindowPos(new Vector2(0, 20));
            ImGui.SetNextWindowSize(new Vector2(Raylib.GetScreenWidth(), 40));
            ImGui.Begin("Toolbar", ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoBringToFrontOnFocus);

            float buttonWidth = 90;
            ImGui.SetCursorPosX((Raylib.GetScreenWidth() - buttonWidth * 2) * 0.5f);

            if (!IsPlaying)
            {
                if (ImGui.Button($"{Icons.Play} Play", new Vector2(buttonWidth, 25)))
                {
                    IsPlaying = true;
                    Log("Runtime simulator context started.");
                    foreach (var entity in engine.CurrentScene.GetEntities())
                    {
                        var script = entity.GetComponent<ScriptComponent>();
                        script?.StartPlay();
                    }
                }
                ImGui.SameLine();
                if (ImGui.Button($"{Icons.Build} Build", new Vector2(buttonWidth, 25)))
                {
                    Log("Compiling standalone presentation distribution builds...");
                    GameBuilder.BuildGame(engine.CurrentScene);
                }
            }
            else
            {
                if (ImGui.Button($"{Icons.Stop} Stop", new Vector2(buttonWidth, 25)))
                {
                    IsPlaying = false;
                    Log("Runtime simulation suspended.");
                    foreach (var entity in engine.CurrentScene.GetEntities())
                    {
                        var script = entity.GetComponent<ScriptComponent>();
                        script?.StopPlay();
                    }
                }
            }
            ImGui.End();
        }

        private void DrawHierarchy()
        {
            ImGui.SetNextWindowPos(new Vector2(0, 60));
            ImGui.SetNextWindowSize(new Vector2(250, Raylib.GetScreenHeight() - 60 - 250));
            ImGui.Begin($"{Icons.Box} Hierarchy", ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoBringToFrontOnFocus);

            foreach (var entity in engine.CurrentScene.GetEntities().ToList())
            {
                bool isSelected = selectedEntity == entity;
                if (ImGui.Selectable(entity.Name, isSelected))
                {
                    selectedEntity = entity;
                }

                if (ImGui.BeginPopupContextItem())
                {
                    if (ImGui.Selectable($"{Icons.Save} Copy Object"))
                    {
                        copiedEntity = entity;
                        Log($"Copied object template: '{copiedEntity.Name}'");
                    }
                    if (ImGui.Selectable($"{Icons.Trash} Delete"))
                    {
                        Log($"Removed Entity: {entity.Name}");
                        engine.CurrentScene.RemoveEntity(entity);
                        if (selectedEntity == entity) selectedEntity = null;
                    }
                    ImGui.EndPopup();
                }
            }

            if (ImGui.BeginPopupContextWindow("HierarchyBlankContext", ImGuiPopupFlags.MouseButtonRight | ImGuiPopupFlags.NoOpenOverItems))
            {
                if (copiedEntity != null)
                {
                    if (ImGui.Selectable("Paste Object"))
                    {
                        PasteCopiedEntity();
                    }
                }
                else
                {
                    ImGui.TextDisabled("Nothing Copied");
                }
                ImGui.EndPopup();
            }

            ImGui.End();
        }

        private void DrawProjectBrowser()
        {
            ImGui.SetNextWindowPos(new Vector2(0, Raylib.GetScreenHeight() - 250));
            ImGui.SetNextWindowSize(new Vector2(Raylib.GetScreenWidth() - 300, 250));
            ImGui.Begin($"{Icons.Folder} Asset Browser", ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoBringToFrontOnFocus);

            if (ImGui.BeginTabBar("BottomTabs"))
            {
                if (ImGui.BeginTabItem("Folder Project"))
                {
                    ImGui.Spacing();
                    ImGui.InputText("Scene Name", ref saveSceneName, 100);
                    ImGui.SameLine();
                    if (ImGui.Button($"{Icons.Save} Save Scene"))
                    {
                        if (!saveSceneName.EndsWith(".json")) saveSceneName += ".json";

                        string fullSavePath = Path.Combine(engine.ProjectFolder, saveSceneName);
                        SceneSerializer.Save(engine.CurrentScene, fullSavePath);
                        Log($"Saved scene configuration down to your directory: {saveSceneName}");
                    }

                    ImGui.Separator();
                    ImGui.TextColored(new Vector4(0.7f, 0.7f, 0.7f, 1.0f), $"Available Scenes in workspace folder:");

                    var files = Directory.GetFiles(engine.ProjectFolder, "*.json");
                    foreach (var file in files)
                    {
                        string fileName = Path.GetFileName(file);
                        if (fileName == "settings.json") continue;

                        ImGui.BulletText(fileName);
                        ImGui.SameLine(300);
                        if (ImGui.Button("Load##" + fileName))
                        {
                            engine.CurrentScene = SceneSerializer.Load(file);
                            selectedEntity = null;

                            // Re-bind all loaded visual model references back onto RAM
                            foreach (var entity in engine.CurrentScene.GetEntities())
                            {
                                entity.GetComponent<MeshRendererComponent>()?.RefreshMesh();
                            }
                            Log($"Loaded active scene maps via: {fileName}");
                        }
                    }

                    ImGui.Separator();
                    ImGui.TextColored(new Vector4(0.7f, 0.7f, 0.7f, 1.0f), "Available Prefabs in workspace folder:");

                    var prefabs = Directory.GetFiles(engine.ProjectFolder, "*.prefab");
                    foreach (var file in prefabs)
                    {
                        string fileName = Path.GetFileName(file);
                        ImGui.BulletText(fileName);
                        ImGui.SameLine(300);
                        if (ImGui.Button("Instantiate##" + fileName))
                        {
                            var instantiated = SceneSerializer.LoadPrefab(file);
                            instantiated.GetComponent<MeshRendererComponent>()?.RefreshMesh();
                            engine.CurrentScene.AddEntity(instantiated);
                            Log($"Instantiated prefab from: {fileName}");
                        }
                    }

                    ImGui.EndTabItem();
                }
                ImGui.EndTabBar();
            }
            ImGui.End();
        }

        private void DrawInspector()
        {
            ImGui.SetNextWindowPos(new Vector2(Raylib.GetScreenWidth() - 300, 60));
            ImGui.SetNextWindowSize(new Vector2(300, Raylib.GetScreenHeight() - 60));
            ImGui.Begin($"{Icons.Search} Inspector", ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoBringToFrontOnFocus);

            if (selectedEntity != null)
            {
                string nameBuffer = selectedEntity.Name;
                // FIXED: Isolated typing buffer preventing blank text naming crashes
                if (ImGui.InputText("Name", ref nameBuffer, 100, ImGuiInputTextFlags.EnterReturnsTrue))
                {
                    if (!string.IsNullOrWhiteSpace(nameBuffer))
                    {
                        string oldName = selectedEntity.Name;
                        selectedEntity.Name = nameBuffer.Trim();
                        Log($"Renamed Entity: '{oldName}' to '{selectedEntity.Name}'");
                    }
                    else
                    {
                        Log("Warning: Object name cannot be completely empty!");
                    }
                }
                ImGui.TextColored(new Vector4(0.5f, 0.5f, 0.5f, 1.0f), "Press [Enter] to confirm renaming");

                ImGui.Separator();

                if (ImGui.CollapsingHeader("Transform", ImGuiTreeNodeFlags.DefaultOpen))
                {
                    ImGui.DragFloat3("Position", ref selectedEntity.Transform.Position, 0.1f);
                    ImGui.DragFloat3("Rotation", ref selectedEntity.Transform.Rotation, 1.0f);
                    ImGui.DragFloat3("Scale", ref selectedEntity.Transform.Scale, 0.1f);
                }

                foreach (var component in selectedEntity.GetComponents())
                {
                    if (component is TransformComponent) continue;

                    if (component is MeshRendererComponent meshRenderer)
                    {
                        if (ImGui.CollapsingHeader("Mesh Renderer", ImGuiTreeNodeFlags.DefaultOpen))
                        {
                            int currentType = (int)meshRenderer.Type;
                            string[] types = { "Cube", "Sphere", "Plane", "Cylinder", "Cone" };
                            if (ImGui.Combo("Type", ref currentType, types, types.Length))
                            {
                                meshRenderer.Type = (MeshType)currentType;
                                meshRenderer.RefreshMesh(); // Dynamic visual regeneration link
                            }

                            Vector4 color = new Vector4(meshRenderer.Tint.R / 255f, meshRenderer.Tint.G / 255f, meshRenderer.Tint.B / 255f, meshRenderer.Tint.A / 255f);
                            if (ImGui.ColorEdit4("Tint", ref color))
                            {
                                meshRenderer.Tint = new Color((byte)(color.X * 255), (byte)(color.Y * 255), (byte)(color.Z * 255), (byte)(color.W * 255));
                            }

                            // Texture dropdown selector
                            string assetsDir = Path.Combine(engine.ProjectFolder, "assets");
                            if (!Directory.Exists(assetsDir))
                            {
                                try { Directory.CreateDirectory(assetsDir); } catch { }
                            }

                            List<string> texFiles = new List<string> { "None" };
                            if (Directory.Exists(assetsDir))
                            {
                                try
                                {
                                    var files = Directory.GetFiles(assetsDir, "*.*")
                                        .Where(f => f.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
                                                    f.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
                                                    f.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase) ||
                                                    f.EndsWith(".bmp", StringComparison.OrdinalIgnoreCase) ||
                                                    f.EndsWith(".tga", StringComparison.OrdinalIgnoreCase))
                                        .Select(Path.GetFileName)
                                        .ToList();
                                    foreach (var file in files)
                                    {
                                        if (file != null) texFiles.Add(file);
                                    }
                                }
                                catch (Exception ex)
                                {
                                    Log($"Error scanning assets: {ex.Message}");
                                }
                            }

                            string currentTex = meshRenderer.TexturePath ?? "None";
                            int selectedIdx = texFiles.IndexOf(currentTex);
                            if (selectedIdx == -1) selectedIdx = 0; // fallback to "None"

                            string[] texArray = texFiles.ToArray();
                            if (ImGui.Combo("Texture", ref selectedIdx, texArray, texArray.Length))
                            {
                                if (selectedIdx == 0)
                                {
                                    meshRenderer.TexturePath = null;
                                }
                                else
                                {
                                    meshRenderer.TexturePath = texArray[selectedIdx];
                                }
                                meshRenderer.RefreshMesh();
                            }
                        }
                    }
                    else if (component is ScriptComponent scriptComp)
                    {
                        if (ImGui.CollapsingHeader("Script", ImGuiTreeNodeFlags.DefaultOpen))
                        {
                            ImGui.InputTextMultiline("Code", ref scriptComp.ScriptCode, 10000, new Vector2(-1, 200));
                        }
                    }
                }

                ImGui.Separator();

                if (ImGui.Button($"{Icons.Box} Save as Prefab", new Vector2(-1, 30)))
                {
                    string fullPrefabPath = Path.Combine(engine.ProjectFolder, selectedEntity.Name + ".prefab");
                    SceneSerializer.SavePrefab(selectedEntity, fullPrefabPath);
                    Log($"Compiled template map to folder: {selectedEntity.Name}.prefab");
                }
                ImGui.Spacing();

                if (ImGui.Button("Add Component", new Vector2(-1, 30)))
                {
                    ImGui.OpenPopup("AddComponentPopup");
                }

                if (ImGui.BeginPopup("AddComponentPopup"))
                {
                    if (ImGui.MenuItem("Mesh Renderer"))
                    {
                        if (selectedEntity.GetComponent<MeshRendererComponent>() == null)
                        {
                            var mr = new MeshRendererComponent(MeshType.Cube);
                            mr.RefreshMesh();
                            selectedEntity.AddComponent(mr);
                        }
                    }
                    if (ImGui.MenuItem("Script Component"))
                    {
                        if (selectedEntity.GetComponent<ScriptComponent>() == null)
                            selectedEntity.AddComponent(new ScriptComponent());
                    }
                    ImGui.EndPopup();
                }
            }
            ImGui.End();
        }

        private void DrawSettingsWindow()
        {
            ImGui.SetNextWindowSize(new Vector2(550, 420), ImGuiCond.FirstUseEver);
            if (!ImGui.Begin($"{Icons.Settings} Editor Preferences", ref showSettingsWindow, ImGuiWindowFlags.NoCollapse))
            {
                ImGui.End();
                return;
            }

            if (ImGui.BeginTabBar("EditorPreferencesTabs"))
            {
                // --- TAB 1: GENERAL INTERFACE ---
                if (ImGui.BeginTabItem("General & UI 🖥️"))
                {
                    ImGui.Spacing();
                    ImGui.TextDisabled("Application Workspace Layout Settings");
                    ImGui.Separator();
                    ImGui.Spacing();

                    // Auto-saves instantly whenever the toggle changes
                    if (ImGui.Checkbox("Enable Live Diagnostic Console Window", ref showConsoleLog))
                    {
                        SaveSettings();
                    }

                    ImGui.Spacing();
                    ImGui.Text("Active Project Workspace Directory:");
                    ImGui.TextColored(new Vector4(0.3f, 0.8f, 0.8f, 1.0f), engine.ProjectFolder);

                    ImGui.EndTabItem();
                }

                // --- TAB 2: VIEWPORT CAMERA ---
                if (ImGui.BeginTabItem("Viewport Camera 📹"))
                {
                    ImGui.Spacing();
                    ImGui.TextDisabled("Editor Viewport Lens Properties");
                    ImGui.Separator();
                    ImGui.Spacing();

                    bool cameraPropsChanged = false;

                    if (ImGui.SliderFloat("Field of View (FOV)", ref editorCamera.FovY, 10.0f, 120.0f, "%.0f°"))
                    {
                        cameraPropsChanged = true;
                    }
                    if (ImGui.SliderFloat("Base Flying Speed", ref cameraSpeed, 0.05f, 2.0f, "%.2f"))
                    {
                        cameraPropsChanged = true;
                    }

                    // Defer saving until the user finishes sliding to avoid clogging up file writes
                    if (cameraPropsChanged && ImGui.IsItemDeactivatedAfterEdit())
                    {
                        SaveSettings();
                    }

                    ImGui.Spacing();
                    ImGui.TextWrapped("Tip: Hold [Left Shift] while manipulating the camera viewport vectors to activate the quick flight multiplier.");

                    ImGui.EndTabItem();
                }

                // --- TAB 3: REBINDABLE KEYBINDS ---
                if (ImGui.BeginTabItem("Keybinds Configuration 🎹"))
                {
                    ImGui.Spacing();
                    ImGui.TextDisabled("Configure custom workspace hotkey bindings below:");
                    ImGui.Spacing();

                    if (ImGui.BeginTable("KeybindsEditorTable", 2, ImGuiTableFlags.Borders | ImGuiTableFlags.RowBg))
                    {
                        ImGui.TableSetupColumn("Workspace Action Command", ImGuiTableColumnFlags.WidthFixed, 260f);
                        ImGui.TableSetupColumn("Assigned Application Input");
                        ImGui.TableHeadersRow();

                        ImGui.TableNextRow();
                        ImGui.TableSetColumnIndex(0); ImGui.Text("Gizmo Translation Mode");
                        ImGui.TableSetColumnIndex(1); DrawKeySelector("##KeyTranslate", ref keyTranslate);

                        ImGui.TableNextRow();
                        ImGui.TableSetColumnIndex(0); ImGui.Text("Gizmo Rotation Mode");
                        ImGui.TableSetColumnIndex(1); DrawKeySelector("##KeyRotate", ref keyRotate);

                        ImGui.TableNextRow();
                        ImGui.TableSetColumnIndex(0); ImGui.Text("Gizmo Scaling Mode");
                        ImGui.TableSetColumnIndex(1); DrawKeySelector("##KeyScale", ref keyScale);

                        ImGui.TableNextRow();
                        ImGui.TableSetColumnIndex(0); ImGui.Text("Focus Viewport on Object");
                        ImGui.TableSetColumnIndex(1); DrawKeySelector("##KeyFocus", ref keyFocus);

                        ImGui.TableNextRow();
                        ImGui.TableSetColumnIndex(0); ImGui.Text("Delete Selected Entity");
                        ImGui.TableSetColumnIndex(1); DrawKeySelector("##KeyDelete", ref keyDelete);

                        ImGui.EndTable();
                    }

                    ImGui.Spacing();
                    ImGui.Separator();
                    ImGui.TextDisabled("Protected Global OS Modifiers:");
                    ImGui.BulletText("Copy Selection Clipboard: [Left Ctrl] + [C]");
                    ImGui.BulletText("Paste Selection Clipboard: [Left Ctrl] + [V]");

                    ImGui.EndTabItem();
                }

                ImGui.EndTabBar();
            }

            ImGui.End();
        }

        private void DrawKeySelector(string IMGUI_ID, ref KeyboardKey inputBinding)
        {
            string[] visibleOptions = { "A", "B", "C", "D", "E", "F", "G", "H", "I", "J", "K", "L", "M", "N", "O", "P", "Q", "R", "S", "T", "U", "V", "W", "X", "Y", "Z", "Delete", "Space" };
            KeyboardKey[] internalValues = {
        KeyboardKey.A, KeyboardKey.B, KeyboardKey.C, KeyboardKey.D, KeyboardKey.E, KeyboardKey.F, KeyboardKey.G, KeyboardKey.H,
        KeyboardKey.I, KeyboardKey.J, KeyboardKey.K, KeyboardKey.L, KeyboardKey.M, KeyboardKey.N, KeyboardKey.O, KeyboardKey.P,
        KeyboardKey.Q, KeyboardKey.R, KeyboardKey.S, KeyboardKey.T, KeyboardKey.U, KeyboardKey.V, KeyboardKey.W, KeyboardKey.X,
        KeyboardKey.Y, KeyboardKey.Z, KeyboardKey.Delete, KeyboardKey.Space
    };

            int indexSelection = Array.IndexOf(internalValues, inputBinding);
            if (indexSelection == -1) indexSelection = 0;

            ImGui.PushItemWidth(-1);
            if (ImGui.Combo(IMGUI_ID, ref indexSelection, visibleOptions, visibleOptions.Length))
            {
                inputBinding = internalValues[indexSelection];
                Log($"Updated keybinding preference to: {visibleOptions[indexSelection]} ⌨️");

                // AUTO-SAVE CHANGES! 💾
                SaveSettings();
            }
            ImGui.PopItemWidth();
        }

        private void DrawConsoleLogWindow()
        {
            ImGui.SetNextWindowPos(new Vector2(260, Raylib.GetScreenHeight() - 250), ImGuiCond.FirstUseEver);
            ImGui.SetNextWindowSize(new Vector2(Raylib.GetScreenWidth() - 560, 200), ImGuiCond.FirstUseEver);

            ImGui.Begin($"{Icons.Terminal} Live Diagnostic Console", ref showConsoleLog);
            if (ImGui.Button("Clear History"))
            {
                logMessages.Clear();
            }
            ImGui.Separator();

            ImGui.BeginChild("LogScrollRegion", new Vector2(0, 0), ImGuiChildFlags.None, ImGuiWindowFlags.HorizontalScrollbar);
            foreach (var log in logMessages)
            {
                Vector4 color = new Vector4(0.85f, 0.85f, 0.85f, 1.0f);
                if (log.Contains("Error")) color = new Vector4(0.9f, 0.3f, 0.3f, 1.0f);
                else if (log.Contains("Saved") || log.Contains("Blueprint")) color = new Vector4(0.3f, 0.8f, 0.8f, 1.0f);
                else if (log.Contains("context started")) color = new Vector4(0.4f, 0.9f, 0.4f, 1.0f);

                ImGui.TextColored(color, log);
            }

            if (ImGui.GetScrollY() >= ImGui.GetScrollMaxY())
                ImGui.SetScrollHereY(1.0f);

            ImGui.EndChild();
            ImGui.End();
        }

        private void DrawCameraSpeedOverlay()
        {
            float windowWidth = 200;
            float windowHeight = 45;

            Vector2 position = new Vector2(
                Raylib.GetScreenWidth() - windowWidth - 10,
                Raylib.GetScreenHeight() - windowHeight - 10
            );

            ImGui.SetNextWindowPos(position, ImGuiCond.Always);
            ImGui.SetNextWindowSize(new Vector2(windowWidth, windowHeight), ImGuiCond.Always);

            ImGuiWindowFlags flags = ImGuiWindowFlags.NoTitleBar |
                                     ImGuiWindowFlags.NoResize |
                                     ImGuiWindowFlags.NoMove |
                                     ImGuiWindowFlags.NoScrollbar |
                                     ImGuiWindowFlags.NoSavedSettings;

            ImGui.Begin("Camera Speed Overlay", flags);

            ImGui.PushItemWidth(-1);
            ImGui.SliderFloat("##CamSpeed", ref cameraSpeed, 0.05f, 2.0f, "Speed: %.2f");
            ImGui.PopItemWidth();

            ImGui.End();
        }
        private string GetSettingsFilePath()
        {
            // Saves 'editor_config.json' safely inside your active engine project folder! 📁
            return Path.Combine(engine.ProjectFolder, "editor_config.json");
        }

        public void SaveSettings()
        {
            try
            {
                var settingsData = new EditorSettings
                {
                    ShowConsoleLog = this.showConsoleLog,
                    CameraFov = this.editorCamera.FovY,
                    CameraSpeed = this.cameraSpeed,
                    KeyTranslate = (int)this.keyTranslate,
                    KeyRotate = (int)this.keyRotate,
                    KeyScale = (int)this.keyScale,
                    KeyFocus = (int)this.keyFocus,
                    KeyDelete = (int)this.keyDelete
                };

                var options = new JsonSerializerOptions { WriteIndented = true };
                string jsonString = JsonSerializer.Serialize(settingsData, options);

                File.WriteAllText(GetSettingsFilePath(), jsonString);
                Log("Editor preferences successfully saved to disk! 💾");
            }
            catch (Exception ex)
            {
                Log($"[Error] Failed to save editor preferences: {ex.Message} ❌");
            }
        }

        public void LoadSettings()
        {
            try
            {
                string filePath = GetSettingsFilePath();
                if (!File.Exists(filePath))
                {
                    Log("No existing preference file found. Using default configurations. ⚙️");
                    return;
                }

                string jsonString = File.ReadAllText(filePath);
                var settingsData = JsonSerializer.Deserialize<EditorSettings>(jsonString);

                if (settingsData != null)
                {
                    this.showConsoleLog = settingsData.ShowConsoleLog;
                    this.editorCamera.FovY = settingsData.CameraFov;
                    this.cameraSpeed = settingsData.CameraSpeed;
                    this.keyTranslate = (KeyboardKey)settingsData.KeyTranslate;
                    this.keyRotate = (KeyboardKey)settingsData.KeyRotate;
                    this.keyScale = (KeyboardKey)settingsData.KeyScale;
                    this.keyFocus = (KeyboardKey)settingsData.KeyFocus;
                    this.keyDelete = (KeyboardKey)settingsData.KeyDelete;

                    Log("Editor preferences successfully loaded! ⚙️");
                }
            }
            catch (Exception ex)
            {
                Log($"[Error] Failed to load editor preferences: {ex.Message} ❌");
            }
        }

        public Editor(Engine engine)
        {
            this.engine = engine;

            // Your existing setup camera code...
            this.editorCamera = new Camera3D();
            this.editorCamera.Position = new Vector3(4, 4, 4);
            this.editorCamera.Target = Vector3.Zero;
            this.editorCamera.Up = new Vector3(0, 1, 0);
            this.editorCamera.FovY = 60.0f;
            this.editorCamera.Projection = CameraProjection.Perspective;

            LoadSettings();
        }
    }
}