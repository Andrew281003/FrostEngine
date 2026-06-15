using Raylib_cs;
using System.Numerics;

namespace FrostEngine
{
    // Define the types of 3D primitive shapes supported by your engine
    public enum MeshType { Cube, Sphere, Plane, Cylinder, Cone }

    // ONE MASTER BLUEPRINT: All engine features derive from this class
    public abstract class Component
    {
        public Entity? Entity { get; set; }

        public virtual void Awake() { }
        public virtual void Start() { }
        public virtual void Update() { }
        public virtual void Draw() { }
    }

    // Component tracking spatial orientation vectors in 3D space
    public class TransformComponent : Component
    {
        public Vector3 Position = Vector3.Zero;
        public Vector3 Rotation = Vector3.Zero;
        public Vector3 Scale = Vector3.One;
    }

    // Handles the vertex generation, color modification, and custom shader binding for objects
    // Handles the vertex generation, color modification, and custom shader binding for objects
    public class MeshRendererComponent : Component
    {
        public MeshType Type { get; set; }
        public Color Tint { get; set; } = Color.White;
        public string? TexturePath { get; set; }

        private Model model;
        private Texture2D texture;
        private bool hasTexture = false;

        public MeshRendererComponent(MeshType type)
        {
            this.Type = type;
            RefreshMesh();
        }

        // Binds procedural geometric meshes into graphics VRAM safely using pointers
        public unsafe void RefreshMesh()
        {
            // First unload previous texture to avoid GPU memory leaks
            if (hasTexture)
            {
                Raylib.UnloadTexture(this.texture);
                hasTexture = false;
            }

            if (Type == MeshType.Cube) this.model = Raylib.LoadModelFromMesh(Raylib.GenMeshCube(1, 1, 1));
            else if (Type == MeshType.Sphere) this.model = Raylib.LoadModelFromMesh(Raylib.GenMeshSphere(0.5f, 16, 16));
            else if (Type == MeshType.Cylinder) this.model = Raylib.LoadModelFromMesh(Raylib.GenMeshCylinder(0.5f, 2f, 16));
            else if (Type == MeshType.Cone) this.model = Raylib.LoadModelFromMesh(Raylib.GenMeshCone(0.5f, 2, 16));
            else if (Type == MeshType.Plane) this.model = Raylib.LoadModelFromMesh(Raylib.GenMeshPlane(10, 10, 1, 1));

            // Accessing native Raylib pointer structures require the unsafe context keyword added to the method above
            if (this.model.Materials != null && this.model.Materials[0].Shader.Id == 0)
            {
                this.model.Materials[0].Shader = Lighting.DefaultShader;
            }

            // Load new texture if path is set
            if (!string.IsNullOrEmpty(TexturePath))
            {
                string fullPath = Path.Combine(Engine.Instance.ProjectFolder, "assets", TexturePath);
                if (File.Exists(fullPath))
                {
                    this.texture = Raylib.LoadTexture(fullPath);
                    if (this.texture.Id > 0)
                    {
                        this.hasTexture = true;
                        if (this.model.Materials != null)
                        {
                            Raylib.SetMaterialTexture(ref this.model.Materials[0], MaterialMapIndex.Albedo, this.texture);
                        }
                    }
                    else
                    {
                        Editor.Log($"Error: Failed to load texture {fullPath}");
                    }
                }
                else
                {
                    Editor.Log($"Warning: Texture not found at {fullPath}");
                }
            }
        }

        public override void Draw()
        {
            if (this.model.MeshCount > 0 && Entity != null)
            {
                // FIX: Pass the Position, Rotation, AND Scale properties down to Raylib 
                // so loaded properties display correctly instead of defaulting to a white void look!
                Raylib.DrawModelEx(
                    this.model,
                    Entity.Transform.Position,
                    new System.Numerics.Vector3(0, 1, 0), // Rotation axis blueprint
                    Entity.Transform.Rotation.Y,          // Rotational angle degree
                    Entity.Transform.Scale,               // Custom loaded size dimensions
                    Tint
                );
            }
        }
    }

    // Stores custom game execution logic scripts as text fields
    public class ScriptComponent : Component
    {
        public string ScriptCode = "// Write runtime engine behavior logic code scripts here...\npublic void OnUpdate() {\n\n}";

        public void StartPlay()
        {
            // Initialize runtime script variables when Play is hit
        }

        public void StopPlay()
        {
            // Suspend running script loops when Stop is hit
        }
    }

    // Point Light components to pass configuration settings down to your shaders
    public class PointLightComponent : Component
    {
        public Vector3 Color = Vector3.One;
        public float Intensity = 1.0f;
        public float Range = 10.0f;
    }
}