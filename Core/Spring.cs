namespace StageSidebar;

struct Spring
{
    public double X, V, T;

    public bool Step(double dt, double w, double damping)
    {
        for (double left = dt; left > 0; left -= 0.004)
        {
            double h = Math.Min(left, 0.004);
            V += (w * w * (T - X) - 2 * damping * w * V) * h;
            X += V * h;
        }
        if (Math.Abs(T - X) > 0.002 || Math.Abs(V) > 0.02) return false;
        (X, V) = (T, 0);
        return true;
    }
}
