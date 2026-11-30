namespace AvGallery.State
{
    public interface IStateful
    {
        void SaveState();
        void LoadState();
        void ClearState();
        bool IsStatePersistent { get; }
    }
}
