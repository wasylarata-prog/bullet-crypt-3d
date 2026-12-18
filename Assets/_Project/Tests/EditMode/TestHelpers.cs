using BulletCrypt.Core;
using NUnit.Framework;

namespace BulletCrypt.Tests.EditMode
{
    internal static class TestHelpers
    {
        public const float Tol = 0.0001f;

        public static void AssertFloat2(Float2 expected, Float2 actual)
        {
            Assert.AreEqual(expected.X, actual.X, Tol, "X mismatch. Expected " + expected + ", got " + actual);
            Assert.AreEqual(expected.Y, actual.Y, Tol, "Y mismatch. Expected " + expected + ", got " + actual);
        }
    }
}
