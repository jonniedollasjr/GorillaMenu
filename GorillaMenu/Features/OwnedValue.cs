using System;

namespace GorillaMenu.Features
{
    // Restore only the value this instance still owns. Another system may have edited it.
    internal sealed class OwnedValue<T>
    {
        private readonly Func<T> read;
        private readonly Action<T> write;
        private readonly Func<T, T, bool> equal;
        private T original;
        private T applied;
        private bool active;

        public OwnedValue(Func<T> read, Action<T> write, Func<T, T, bool> equal)
        {
            this.read = read;
            this.write = write;
            this.equal = equal;
        }

        public T Original => original;
        public bool IsCurrent => active && equal(read(), applied);

        public void Apply(T value)
        {
            if (!active)
            {
                original = read();
                active = true;
            }

            applied = value;
            write(value);
        }

        public void Restore()
        {
            try
            {
                if (IsCurrent)
                    write(original);
            }
            finally
            {
                active = false;
            }
        }
    }
}
