namespace UnityEngine.SceneManagement
{
    public struct SceneHandle
    {
        public int Value;
        public static implicit operator int(SceneHandle value) { return value.Value; }
    }

    public struct Scene
    {
        public SceneHandle handle { get { return new SceneHandle { Value = 37 }; } }
    }
}
