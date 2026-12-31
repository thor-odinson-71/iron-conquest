using System;
public static class FlagHelper
{
    public static void AddFlag<T>(ref T currentState, T stateToAdd) where T : struct, Enum
    {
        ulong current = Convert.ToUInt64(currentState);
        ulong add = Convert.ToUInt64(stateToAdd);

        currentState = (T)Enum.ToObject(typeof(T), current | add);
    }

    public static void RemoveFlag<T>(ref T currentState, T stateToRemove) where T : struct, Enum
    {
        ulong current = Convert.ToUInt64(currentState);
        ulong remove = Convert.ToUInt64(stateToRemove);

        currentState = (T)Enum.ToObject(typeof(T), current & ~remove);
    }

    public static bool HasFlag<T>(T currentState, T stateToCheck) where T : struct, Enum
    {
        ulong current = Convert.ToUInt64(currentState);
        ulong check = Convert.ToUInt64(stateToCheck);

        return (current & check) != 0;
    }

    public static void SetFlag<T>(ref T currentState, T newState) where T : struct, Enum
    {
        currentState = newState;
    }
}
