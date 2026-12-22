namespace GorillaMenu.Input
{
    // A device must report a release before it can generate a new press.
    internal sealed class InputLatch
    {
        private bool armed;
        public bool Held { get; private set; }
        public bool Pressed { get; private set; }
        public bool Released { get; private set; }

        public void Sample(bool available, bool down)
        {
            Pressed = Released = false;
            if (!available)
            {
                Reset();
                return;
            }

            if (!armed)
            {
                armed = !down;
                return;
            }

            Pressed = down && !Held;
            Released = !down && Held;
            Held = down;
        }

        public void Reset()
        {
            armed = Held = Pressed = Released = false;
        }
    }

    internal sealed class ScrollInput
    {
        private int direction;
        private float next;
        private bool armed;

        public int Sample(float axis, float now)
        {
            if (System.Math.Abs(axis) <= 0.32f)
            {
                direction = 0;
                armed = true;
                return 0;
            }

            if (!armed || System.Math.Abs(axis) < 0.63f)
                return 0;

            int requested = axis > 0f ? -1 : 1;
            if (direction != requested)
            {
                direction = requested;
                next = now + 0.32f;
                return direction;
            }

            if (now < next)
                return 0;

            next = now + 0.18f;
            return direction;
        }

        public void Reset()
        {
            direction = 0;
            next = 0f;
            armed = false;
        }
    }
}
