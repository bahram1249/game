namespace Moba.Server.Simulation;

public readonly record struct SimVec(float X, float Z)
{
    public float DistanceSq(SimVec other) => (X - other.X) * (X - other.X) + (Z - other.Z) * (Z - other.Z);
    public float Distance(SimVec other) => MathF.Sqrt(DistanceSq(other));
    public static SimVec operator +(SimVec a, SimVec b) => new(a.X + b.X, a.Z + b.Z);
    public static SimVec operator -(SimVec a, SimVec b) => new(a.X - b.X, a.Z - b.Z);
    public static SimVec operator *(SimVec a, float s) => new(a.X * s, a.Z * s);
    public SimVec Normalized()
    {
        var len = MathF.Sqrt(X * X + Z * Z);
        return len < 0.0001f ? this : new SimVec(X / len, Z / len);
    }
    public SimVec DirectionTo(SimVec other)
    {
        var d = other - this;
        return d.Normalized();
    }
}
