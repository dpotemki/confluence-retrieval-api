using System.Runtime.InteropServices;

namespace ConfluenceRetrievalApi.Services.Embeddings;

internal static class VectorMath
{
    public static byte[] Serialize(float[] vector)
    {
        var bytes = new byte[vector.Length * sizeof(float)];
        Buffer.BlockCopy(vector, 0, bytes, 0, bytes.Length);
        return bytes;
    }

    public static float[] Deserialize(byte[] bytes)
    {
        if (bytes.Length == 0)
            return [];

        return MemoryMarshal.Cast<byte, float>(bytes).ToArray();
    }

    public static float[] Normalize(float[] vector)
    {
        if (vector.Length == 0)
            return vector;

        double sum = 0;

        foreach (var value in vector)
            sum += value * value;

        if (sum <= double.Epsilon)
            return vector;

        var scale = 1d / Math.Sqrt(sum);

        for (var i = 0; i < vector.Length; i++)
            vector[i] = (float)(vector[i] * scale);

        return vector;
    }

    public static double Dot(ReadOnlySpan<float> left, ReadOnlySpan<float> right)
    {
        var length = Math.Min(left.Length, right.Length);
        double sum = 0;

        for (var i = 0; i < length; i++)
            sum += left[i] * right[i];

        return sum;
    }
}
