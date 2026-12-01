namespace PerformancePatterns.Benchmarks.Lab;

using System.Diagnostics.CodeAnalysis;
using System.Reflection;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Jobs;

// GEN-03 study: reflection invocation without the argument array
// Question: GEN-01 (Emit) is unavailable under Native AOT, so the AOT path keeps calling ConstructorInfo.Invoke /
// PropertyInfo.SetValue, which allocate an object?[] per call (24 + 8n bytes, and SetValue allocates one inside the
// runtime on AOT and Mono). ConstructorInvoker / MethodInvoker (.NET 8+) and CreateDelegate<T> both avoid it - at
// what cost per call?
[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class ReflectionConstructBenchmark
{
    private static readonly ConstructorInfo Constructor = typeof(AccessorTarget).GetConstructor([typeof(int)])!;

    private static readonly ConstructorInvoker Invoker = ConstructorInvoker.Create(Constructor);

    private static readonly Func<int, AccessorTarget> TypedFactory = typeof(AccessorTarget)
        .GetMethod(nameof(AccessorTarget.Create), BindingFlags.Public | BindingFlags.Static)!
        .CreateDelegate<Func<int, AccessorTarget>>();

    // Boxed once so that the measured difference is the argument array, not the boxing of the value
    private static readonly object BoxedValue = 42;

    // ❌ An object?[] per call, and a thrown exception is wrapped in TargetInvocationException
    [Benchmark(Baseline = true)]
    public object InvokeWithArgumentArray() => Constructor.Invoke([BoxedValue]);

    // ✅ No array - the invoker takes up to 4 arguments directly, or a Span beyond that
    [Benchmark]
    public object InvokeWithConstructorInvoker() => Invoker.Invoke(BoxedValue)!;

    // ✅ A typed delegate built once - nothing is boxed either
    [Benchmark]
    public object InvokeWithTypedDelegate() => TypedFactory(42);

    public static void Verify()
    {
        var benchmark = new ReflectionConstructBenchmark();
        var created = new[]
        {
            benchmark.InvokeWithArgumentArray(),
            benchmark.InvokeWithConstructorInvoker(),
            benchmark.InvokeWithTypedDelegate(),
        };
        foreach (var value in created)
        {
            if (value is not AccessorTarget { Value: 42 })
            {
                throw new InvalidOperationException("Verify failed. ReflectionConstruct");
            }
        }

        // The argument array path wraps the callee exception, the invoker path does not
        var throwing = typeof(ThrowingTarget).GetConstructor([typeof(int)])!;
        try
        {
            throwing.Invoke([BoxedValue]);
            throw new InvalidOperationException("Verify failed. ReflectionConstruct wrapping");
        }
        catch (TargetInvocationException)
        {
            // Expected
        }

        try
        {
            ConstructorInvoker.Create(throwing).Invoke(BoxedValue);
            throw new InvalidOperationException("Verify failed. ReflectionConstruct unwrapped");
        }
        catch (ArgumentOutOfRangeException)
        {
            // Expected: the invoker lets the original exception through
        }
    }
}

// GEN-03 study: property accessors through reflection
[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class ReflectionAccessorBenchmark
{
    private static readonly PropertyInfo Property = typeof(AccessorTarget).GetProperty(nameof(AccessorTarget.Value))!;

    private static readonly MethodInvoker SetterInvoker = MethodInvoker.Create(Property.SetMethod!);

    private static readonly Action<AccessorTarget, int> TypedSetter = Property.SetMethod!.CreateDelegate<Action<AccessorTarget, int>>();

    private static readonly object BoxedValue = 42;

    private readonly AccessorTarget target = new();

    // ❌ SetValue builds the argument array inside the runtime (CoreCLR elides it, Native AOT and Mono do not)
    [Benchmark(Baseline = true)]
    public int SetWithSetValue()
    {
        Property.SetValue(target, BoxedValue);
        return target.Value;
    }

    // ✅ MethodInvoker takes the argument directly
    [Benchmark]
    public int SetWithMethodInvoker()
    {
        SetterInvoker.Invoke(target, BoxedValue);
        return target.Value;
    }

    // ✅ A typed delegate built once - no boxing at all
    [Benchmark]
    public int SetWithTypedDelegate()
    {
        TypedSetter(target, 42);
        return target.Value;
    }

    public static void Verify()
    {
        var benchmark = new ReflectionAccessorBenchmark();
        if ((benchmark.SetWithSetValue() != 42) ||
            (benchmark.SetWithMethodInvoker() != 42) ||
            (benchmark.SetWithTypedDelegate() != 42))
        {
            throw new InvalidOperationException("Verify failed. ReflectionAccessor");
        }
    }
}

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class ReflectionGetterBenchmark
{
    private static readonly PropertyInfo Property = typeof(AccessorTarget).GetProperty(nameof(AccessorTarget.Value))!;

    private static readonly MethodInfo GetMethod = Property.GetMethod!;

    private static readonly MethodInvoker GetterInvoker = MethodInvoker.Create(Property.GetMethod!);

    private static readonly Func<AccessorTarget, int> TypedGetter = Property.GetMethod!.CreateDelegate<Func<AccessorTarget, int>>();

    private readonly AccessorTarget target = new(42);

    // ❌ GetValue boxes the value it returns, and builds an argument array inside the runtime on AOT and Mono
    [Benchmark(Baseline = true)]
    public int GetWithGetValue() => (int)Property.GetValue(target)!;

    // ✅ MethodInvoker takes no argument array, but still boxes the value
    [Benchmark]
    public int GetWithMethodInvoker() => (int)GetterInvoker.Invoke(target)!;

    [Benchmark]
    public int GetWithGetMethodInvoke() => (int)GetMethod.Invoke(target, null)!;

    // ✅ A typed delegate built once - no boxing at all
    [Benchmark]
    public int GetWithTypedDelegate() => TypedGetter(target);

    public static void Verify()
    {
        var benchmark = new ReflectionGetterBenchmark();
        if ((benchmark.GetWithGetValue() != 42) ||
            (benchmark.GetWithMethodInvoker() != 42) ||
            (benchmark.GetWithGetMethodInvoke() != 42) ||
            (benchmark.GetWithTypedDelegate() != 42))
        {
            throw new InvalidOperationException("Verify failed. ReflectionGetter");
        }
    }
}

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class ReflectionCreateBenchmark
{
    private const DynamicallyAccessedMemberTypes Constructors = DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.NonPublicConstructors;

    private const BindingFlags CreateFlags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DoNotWrapExceptions;

    private static readonly ConstructorInfo Constructor = typeof(AccessorTarget).GetConstructor(Type.EmptyTypes)!;

    private static readonly ConstructorInvoker Invoker = ConstructorInvoker.Create(Constructor);

    [DynamicallyAccessedMembers(Constructors)]
    private readonly Type targetType = typeof(AccessorTarget);

    [Benchmark(Baseline = true)]
    public object ActivatorCreateInstanceType() => Activator.CreateInstance(targetType)!;

    [Benchmark]
    public object ActivatorCreateInstanceGeneric() => Activator.CreateInstance<AccessorTarget>();

    [Benchmark]
    public object ConstructorInvokerInvoke() => Invoker.Invoke();

    [Benchmark]
    public object ConstructorInfoInvoke() => Constructor.Invoke(null);

    [Benchmark]
    public object ConstructorInfoInvokeDoNotWrap() => Constructor.Invoke(BindingFlags.DoNotWrapExceptions, null, null, null);

    [Benchmark]
    public object ActivatorCreateInstanceFlags() => Activator.CreateInstance(targetType, CreateFlags, null, null, null)!;

    public static void Verify()
    {
        var benchmark = new ReflectionCreateBenchmark();
        var created = new[]
        {
            benchmark.ActivatorCreateInstanceType(),
            benchmark.ActivatorCreateInstanceGeneric(),
            benchmark.ConstructorInvokerInvoke(),
            benchmark.ConstructorInfoInvoke(),
            benchmark.ConstructorInfoInvokeDoNotWrap(),
            benchmark.ActivatorCreateInstanceFlags(),
        };
        foreach (var value in created)
        {
            if (value is not AccessorTarget { Value: 0 })
            {
                throw new InvalidOperationException("Verify failed. ReflectionCreate");
            }
        }

        var throwingType = typeof(ThrowingDefaultTarget);
        var throwing = throwingType.GetConstructor(Type.EmptyTypes)!;
        ExpectWrapped(() => Activator.CreateInstance(throwingType));
        ExpectWrapped(Activator.CreateInstance<ThrowingDefaultTarget>);
        ExpectWrapped(CreateNew<ThrowingDefaultTarget>);
        ExpectUnwrapped(() => Activator.CreateInstance(throwingType, CreateFlags, null, null, null));
        ExpectUnwrapped(() => throwing.Invoke(BindingFlags.DoNotWrapExceptions, null, null, null));
        ExpectUnwrapped(() => ConstructorInvoker.Create(throwing).Invoke());
    }

    private static T CreateNew<T>()
        where T : new() => new();

    private static void ExpectWrapped(Func<object?> create)
    {
        try
        {
            create();
        }
        catch (TargetInvocationException ex) when (ex.InnerException is InvalidOperationException)
        {
            return;
        }

        throw new InvalidOperationException("Verify failed. ReflectionCreate wrapping");
    }

    private static void ExpectUnwrapped(Func<object?> create)
    {
        try
        {
            create();
        }
        catch (InvalidOperationException)
        {
            return;
        }

        throw new InvalidOperationException("Verify failed. ReflectionCreate unwrapped");
    }
}

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class ReflectionMethodBenchmark
{
    private static readonly MethodInfo Method = typeof(AccessorTarget).GetMethod(nameof(AccessorTarget.Twice))!;

    private static readonly MethodInvoker Invoker = MethodInvoker.Create(Method);

    private static readonly Func<AccessorTarget, int> TypedMethod = Method.CreateDelegate<Func<AccessorTarget, int>>();

    private readonly AccessorTarget target = new(21);

    [Benchmark(Baseline = true)]
    public int InvokeWithMethodInfo() => (int)Method.Invoke(target, null)!;

    [Benchmark]
    public int InvokeWithMethodInvoker() => (int)Invoker.Invoke(target)!;

    [Benchmark]
    public int InvokeWithTypedDelegate() => TypedMethod(target);

    public static void Verify()
    {
        var benchmark = new ReflectionMethodBenchmark();
        if ((benchmark.InvokeWithMethodInfo() != 42) ||
            (benchmark.InvokeWithMethodInvoker() != 42) ||
            (benchmark.InvokeWithTypedDelegate() != 42))
        {
            throw new InvalidOperationException("Verify failed. ReflectionMethod");
        }

        VerifyConversion(nameof(ConversionTarget.Widen), 7, 7L);
        VerifyConversion(nameof(ConversionTarget.Underlying), DayOfWeek.Friday, 5);
        VerifyConversion(nameof(ConversionTarget.Widen), "7", null);
        VerifyConversion(nameof(ConversionTarget.Underlying), 5L, null);
    }

    private static void VerifyConversion(string name, object argument, object? expected)
    {
        var method = typeof(ConversionTarget).GetMethod(name)!;
        var viaMethodInfo = Capture(() => method.Invoke(null, BindingFlags.DoNotWrapExceptions, null, [argument], null));
        var viaInvoker = Capture(() => MethodInvoker.Create(method).Invoke(null, argument));
        if (!Equals(viaMethodInfo, viaInvoker) || ((expected is not null) && !Equals(viaMethodInfo, expected)))
        {
            throw new InvalidOperationException($"Verify failed. ReflectionMethod conversion {name}");
        }
    }

    private static object? Capture(Func<object?> invoke)
    {
        try
        {
            return invoke();
        }
        catch (ArgumentException ex)
        {
            return ex.GetType();
        }
    }
}

[Config(typeof(BenchmarkConfig))]
[MediumRunJob(RuntimeMoniker.Net11_0)]
public class ReflectionVoidMethodBenchmark
{
    private static readonly MethodInfo Method = typeof(AccessorTarget).GetMethod(nameof(AccessorTarget.Reset))!;

    private static readonly MethodInvoker Invoker = MethodInvoker.Create(Method);

    private static readonly Action<AccessorTarget> TypedMethod = Method.CreateDelegate<Action<AccessorTarget>>();

    private readonly AccessorTarget target = new();

    [Benchmark(Baseline = true)]
    public int InvokeWithMethodInfo()
    {
        Method.Invoke(target, null);
        return target.Value;
    }

    [Benchmark]
    public int InvokeWithMethodInvoker()
    {
        Invoker.Invoke(target);
        return target.Value;
    }

    [Benchmark]
    public int InvokeWithTypedDelegate()
    {
        TypedMethod(target);
        return target.Value;
    }

    public static void Verify()
    {
        var benchmark = new ReflectionVoidMethodBenchmark();
        if ((benchmark.InvokeWithMethodInfo() != 42) ||
            (benchmark.InvokeWithMethodInvoker() != 42) ||
            (benchmark.InvokeWithTypedDelegate() != 42))
        {
            throw new InvalidOperationException("Verify failed. ReflectionVoidMethod");
        }
    }
}

public sealed class AccessorTarget
{
    public AccessorTarget()
    {
    }

    public AccessorTarget(int value)
    {
        Value = value;
    }

    public int Value { get; set; }

    public static AccessorTarget Create(int value) => new(value);

    public int Twice() => Value * 2;

    public void Reset() => Value = 42;
}

public sealed class ThrowingTarget
{
    public ThrowingTarget(int value) => throw new ArgumentOutOfRangeException(nameof(value));
}

public sealed class ThrowingDefaultTarget
{
    public ThrowingDefaultTarget() => throw new InvalidOperationException();
}

public static class ConversionTarget
{
    public static long Widen(long value) => value;

    public static int Underlying(int value) => value;
}
