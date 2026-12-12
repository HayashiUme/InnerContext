namespace InnerContext.Utilities;

public sealed class Il2CppArgument<T>
{
    public T Value {get;}
    public Il2CppArgument(T value) => Value=value; 
    public static implicit operator Il2CppArgument<T>(T value)=>new(value);
}