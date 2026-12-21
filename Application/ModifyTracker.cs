namespace Application
{
    public class ModifyTracker<T>
    {
        private T current;
        private bool modified = false;

        public ModifyTracker(T t)
        {
            this.current = t;
        }

        public T Value 
        {
            get => current;
            set {
                current = value;
                modified = true;
            }
        }

        public bool Modified => modified;
    }

    public class ModifyTracker
    {
        public static ModifyTracker<T> Track<T>(T t) => new ModifyTracker<T>(t);
    }
}
