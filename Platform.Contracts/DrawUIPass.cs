namespace Platform.Contracts
{
    public class DrawUIPass
    {
        public required IUIDrawer Drawer { get; init; }
    }

    public interface IUIDrawer
    {
        void Render(IDraw draw);
    }
}
