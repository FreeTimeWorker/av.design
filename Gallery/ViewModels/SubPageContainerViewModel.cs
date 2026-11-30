namespace AvGallery.ViewModels
{
    public abstract class SubPageContainerViewModel : ViewModelBase
    {
        public abstract void ShowSubPage(string subPage, bool loadState = false);
    }
}
