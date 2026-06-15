namespace FrostEngine
{
    // FIX: Duplicate Component class removed from here, using the master version in Components.cs!

    public class Entity
        {
            public string Name { get; set; }
            
            // FIX: Transform is now a rock-solid, permanent reference that cannot be duplicated or lost!
            public TransformComponent Transform { get; private set; }
            
            private List<Component> components = new List<Component>();
    
            public Entity(string name = "Entity")
            {
                Name = name;
                
                // Explicitly allocate the single true transform for this object
                Transform = new TransformComponent();
                Transform.Scale = new System.Numerics.Vector3(1.0f, 1.0f, 1.0f);
                
                // Add it to the core component tracking layout list
                Transform.Entity = this;
                components.Add(Transform);
            }
    
            public void AddComponent(Component component)
            {
                component.Entity = this;
    
                // FIX: If something tries to add another TransformComponent (like during a file load),
                // copy its values into our master Transform instead of stacking duplicate components!
                if (component is TransformComponent loadedTransform && loadedTransform != Transform)
                {
                    Transform.Position = loadedTransform.Position;
                    Transform.Rotation = loadedTransform.Rotation;
                    Transform.Scale = loadedTransform.Scale;
                    return; // Discard the duplicate container safely!
                }
    
                components.Add(component);
                component.Awake();
            }
    
            public T? GetComponent<T>() where T : Component
            {
                foreach (var comp in components)
                {
                    if (comp is T tComp) return tComp;
                }
                return null;
            }
            
            public IEnumerable<Component> GetComponents()
            {
                return components;
            }
    
            public void Update()
            {
                foreach (var comp in components)
                {
                    comp.Update();
                }
            }
    
            public void Draw()
            {
                foreach (var comp in components)
                {
                    comp.Draw();
                }
            }
        }

    public class Scene
    {
        private List<Entity> entities = new List<Entity>();

        public void AddEntity(Entity entity)
        {
            entities.Add(entity);
        }

        public void RemoveEntity(Entity entity)
        {
            entities.Remove(entity);
        }

        public IEnumerable<Entity> GetEntities() => entities;

        public void Update()
        {
            foreach (var entity in entities)
            {
                entity.Update();
            }
        }

        public void Draw()
        {
            foreach (var entity in entities)
            {
                entity.Draw();
            }
        }
    }
}