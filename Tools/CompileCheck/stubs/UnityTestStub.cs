// Verification-only stub for UnityEngine.TestTools (Unity Test Framework).
// The real assembly ships with the Editor; this exists so a plain C# compiler
// can type-check Assets/Tests outside Unity. Never part of the game.
namespace UnityEngine.TestTools
{
    public class UnityTestAttribute : System.Attribute { }
    public static class LogAssert { public static void NoUnexpectedReceived() { } }
}
