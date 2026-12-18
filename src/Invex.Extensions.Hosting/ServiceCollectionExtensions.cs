namespace Invex.Extensions.Hosting;

/// <summary>
///     Provides extension methods for <see cref="IServiceCollection" /> that register a single implementation type
///     under multiple service types ("forwarded" registrations) while sharing one instance per lifetime.
/// </summary>
/// <remarks>
///     <para>
///         The standard <c>AddSingleton</c>/<c>AddScoped</c> methods create an independent instance per service type
///         when the same implementation is registered multiple times. The overloads in this class instead register the
///         implementation type once and forward each service type to it, so resolving any of the service types yields
///         the same instance (per scope, for scoped registrations). <c>TImplementation</c> itself is
///         also resolvable and returns that same instance. Singleton registrations share one instance for the
///         application lifetime; scoped registrations share one instance within each scope, and different scopes
///         receive different instances.
///     </para>
///     <para>
///         The <c>AddHostedService</c> overloads additionally register the implementation as an
///         <see cref="IHostedService" />, allowing other components to interact with the running hosted service
///         through its service interfaces.
///     </para>
///     <para>
///         The container owns the shared instance and disposes it when the provider (or scope) is disposed. With
///         <c>Microsoft.Extensions.DependencyInjection</c> 11 or later, <c>Dispose</c>/<c>DisposeAsync</c> is called
///         once. Earlier versions track every disposable object a factory registration returns, and each forwarded
///         service type is a factory registration, so they call it once for the <c>TImplementation</c> registration
///         and once more for each forwarded registration that was resolved. Implementations should make disposal
///         idempotent.
///     </para>
///     <para>
///         Registrations are appended unconditionally, like the framework's own <c>AddSingleton</c> and
///         <c>AddScoped</c> methods; they are not conditional <c>TryAdd</c> registrations.
///     </para>
///     <para>
///         In the <c>net10.0</c> and <c>net11.0</c> builds, the <c>TImplementation</c> type parameter of every overload is
///         annotated with <c>[DynamicallyAccessedMembers]</c>
///         (<c>DynamicallyAccessedMemberTypes.PublicConstructors</c>), so the constructors required by the
///         dependency injection container are preserved under trimming.
///     </para>
/// </remarks>
/// <example>
///     <code>
///         // MyService implements both IFoo and IBar; both resolve to the same singleton.
///         services.AddSingleton&lt;IFoo, IBar, MyService&gt;();
///
///         // All three resolve to the same object:
///         var foo = provider.GetRequiredService&lt;IFoo&gt;();
///         var bar = provider.GetRequiredService&lt;IBar&gt;();
///         var service = provider.GetRequiredService&lt;MyService&gt;();
/// 
///         // MyWorker implements IWorkerStatus and IHostedService; the running hosted service
///         // instance is also resolvable as IWorkerStatus.
///         services.AddHostedService&lt;IWorkerStatus, MyWorker&gt;();
///     </code>
/// </example>
[PublicAPI]
public static class ServiceCollectionExtensions
{
    /// <summary>
    ///     Adds a singleton service of the types specified in <typeparamref name="TService1" />,
    ///     <typeparamref name="TService2" />
    ///     with an implementation type specified in <typeparamref name="TImplementation" /> to the specified
    ///     <see cref="IServiceCollection" />.
    /// </summary>
    /// <typeparam name="TService1">The first type of the service to add.</typeparam>
    /// <typeparam name="TService2">The second type of the service to add.</typeparam>
    /// <typeparam name="TImplementation">The type of the implementation to use.</typeparam>
    /// <param name="services">The <see cref="IServiceCollection" /> to add the service to.</param>
    /// <returns>A reference to this instance after the operation has completed.</returns>
    /// <remarks>All service registrations will share the same instance of the implementation type.</remarks>
    /// <seealso cref="ServiceLifetime.Singleton" />
    public static IServiceCollection AddSingleton<TService1, TService2,
        #if NET8_0_OR_GREATER
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
        #endif
        TImplementation>(this IServiceCollection services)
        where TService1 : class
        where TService2 : class
        where TImplementation : class, TService1, TService2 =>
        services
            .AddSingleton<TImplementation>()
            .AddSingleton<TService1, TImplementation>(serviceProvider =>
                serviceProvider.GetRequiredService<TImplementation>())
            .AddSingleton<TService2, TImplementation>(serviceProvider =>
                serviceProvider.GetRequiredService<TImplementation>());

    /// <summary>
    ///     Adds a singleton service of the types specified in <typeparamref name="TService1" />,
    ///     <typeparamref name="TService2" />,
    ///     <typeparamref name="TService3" />
    ///     with an implementation type specified in <typeparamref name="TImplementation" /> to the specified
    ///     <see cref="IServiceCollection" />.
    /// </summary>
    /// <typeparam name="TService1">The first type of the service to add.</typeparam>
    /// <typeparam name="TService2">The second type of the service to add.</typeparam>
    /// <typeparam name="TService3">The third type of the service to add.</typeparam>
    /// <typeparam name="TImplementation">The type of the implementation to use.</typeparam>
    /// <param name="services">The <see cref="IServiceCollection" /> to add the service to.</param>
    /// <returns>A reference to this instance after the operation has completed.</returns>
    /// <remarks>All service registrations will share the same instance of the implementation type.</remarks>
    /// <seealso cref="ServiceLifetime.Singleton" />
    public static IServiceCollection AddSingleton<TService1, TService2, TService3,
        #if NET8_0_OR_GREATER
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
        #endif
        TImplementation>(this IServiceCollection services)
        where TService1 : class
        where TService2 : class
        where TService3 : class
        where TImplementation : class, TService1, TService2, TService3 =>
        services
            .AddSingleton<TImplementation>()
            .AddSingleton<TService1, TImplementation>(serviceProvider =>
                serviceProvider.GetRequiredService<TImplementation>())
            .AddSingleton<TService2, TImplementation>(serviceProvider =>
                serviceProvider.GetRequiredService<TImplementation>())
            .AddSingleton<TService3, TImplementation>(serviceProvider =>
                serviceProvider.GetRequiredService<TImplementation>());

    /// <summary>
    ///     Adds a singleton service of the types specified in <typeparamref name="TService1" />,
    ///     <typeparamref name="TService2" />,
    ///     <typeparamref name="TService3" />, <typeparamref name="TService4" />
    ///     with an implementation type specified in <typeparamref name="TImplementation" /> to the specified
    ///     <see cref="IServiceCollection" />.
    /// </summary>
    /// <typeparam name="TService1">The first type of the service to add.</typeparam>
    /// <typeparam name="TService2">The second type of the service to add.</typeparam>
    /// <typeparam name="TService3">The third type of the service to add.</typeparam>
    /// <typeparam name="TService4">The fourth type of the service to add.</typeparam>
    /// <typeparam name="TImplementation">The type of the implementation to use.</typeparam>
    /// <param name="services">The <see cref="IServiceCollection" /> to add the service to.</param>
    /// <returns>A reference to this instance after the operation has completed.</returns>
    /// <remarks>All service registrations will share the same instance of the implementation type.</remarks>
    /// <seealso cref="ServiceLifetime.Singleton" />
    public static IServiceCollection AddSingleton<TService1, TService2, TService3, TService4,
        #if NET8_0_OR_GREATER
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
        #endif
        TImplementation>(this IServiceCollection services)
        where TService1 : class
        where TService2 : class
        where TService3 : class
        where TService4 : class
        where TImplementation : class, TService1, TService2, TService3, TService4 =>
        services
            .AddSingleton<TImplementation>()
            .AddSingleton<TService1, TImplementation>(serviceProvider =>
                serviceProvider.GetRequiredService<TImplementation>())
            .AddSingleton<TService2, TImplementation>(serviceProvider =>
                serviceProvider.GetRequiredService<TImplementation>())
            .AddSingleton<TService3, TImplementation>(serviceProvider =>
                serviceProvider.GetRequiredService<TImplementation>())
            .AddSingleton<TService4, TImplementation>(serviceProvider =>
                serviceProvider.GetRequiredService<TImplementation>());

    /// <summary>
    ///     Adds a singleton service of the types specified in <typeparamref name="TService1" />,
    ///     <typeparamref name="TService2" />,
    ///     <typeparamref name="TService3" />, <typeparamref name="TService4" />, <typeparamref name="TService5" />
    ///     with an implementation type specified in <typeparamref name="TImplementation" /> to the specified
    ///     <see cref="IServiceCollection" />.
    /// </summary>
    /// <typeparam name="TService1">The first type of the service to add.</typeparam>
    /// <typeparam name="TService2">The second type of the service to add.</typeparam>
    /// <typeparam name="TService3">The third type of the service to add.</typeparam>
    /// <typeparam name="TService4">The fourth type of the service to add.</typeparam>
    /// <typeparam name="TService5">The fifth type of the service to add.</typeparam>
    /// <typeparam name="TImplementation">The type of the implementation to use.</typeparam>
    /// <param name="services">The <see cref="IServiceCollection" /> to add the service to.</param>
    /// <returns>A reference to this instance after the operation has completed.</returns>
    /// <remarks>All service registrations will share the same instance of the implementation type.</remarks>
    /// <seealso cref="ServiceLifetime.Singleton" />
    public static IServiceCollection AddSingleton<TService1, TService2, TService3, TService4, TService5,
        #if NET8_0_OR_GREATER
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
        #endif
        TImplementation>(this IServiceCollection services)
        where TService1 : class
        where TService2 : class
        where TService3 : class
        where TService4 : class
        where TService5 : class
        where TImplementation : class, TService1, TService2, TService3, TService4, TService5 =>
        services
            .AddSingleton<TImplementation>()
            .AddSingleton<TService1, TImplementation>(serviceProvider =>
                serviceProvider.GetRequiredService<TImplementation>())
            .AddSingleton<TService2, TImplementation>(serviceProvider =>
                serviceProvider.GetRequiredService<TImplementation>())
            .AddSingleton<TService3, TImplementation>(serviceProvider =>
                serviceProvider.GetRequiredService<TImplementation>())
            .AddSingleton<TService4, TImplementation>(serviceProvider =>
                serviceProvider.GetRequiredService<TImplementation>())
            .AddSingleton<TService5, TImplementation>(serviceProvider =>
                serviceProvider.GetRequiredService<TImplementation>());

    /// <summary>
    ///     Adds a scoped service of the types specified in <typeparamref name="TService1" />,
    ///     <typeparamref name="TService2" />
    ///     with an implementation type specified in <typeparamref name="TImplementation" /> to the specified
    ///     <see cref="IServiceCollection" />.
    /// </summary>
    /// <typeparam name="TService1">The first type of the service to add.</typeparam>
    /// <typeparam name="TService2">The second type of the service to add.</typeparam>
    /// <typeparam name="TImplementation">The type of the implementation to use.</typeparam>
    /// <param name="services">The <see cref="IServiceCollection" /> to add the service to.</param>
    /// <returns>A reference to this instance after the operation has completed.</returns>
    /// <remarks>All service registrations will share the same instance of the implementation type within a scope.</remarks>
    /// <seealso cref="ServiceLifetime.Scoped" />
    public static IServiceCollection AddScoped<TService1, TService2,
        #if NET8_0_OR_GREATER
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
        #endif
        TImplementation>(this IServiceCollection services)
        where TService1 : class
        where TService2 : class
        where TImplementation : class, TService1, TService2 =>
        services
            .AddScoped<TImplementation>()
            .AddScoped<TService1, TImplementation>(serviceProvider =>
                serviceProvider.GetRequiredService<TImplementation>())
            .AddScoped<TService2, TImplementation>(serviceProvider =>
                serviceProvider.GetRequiredService<TImplementation>());

    /// <summary>
    ///     Adds a scoped service of the types specified in <typeparamref name="TService1" />,
    ///     <typeparamref name="TService2" />,
    ///     <typeparamref name="TService3" />
    ///     with an implementation type specified in <typeparamref name="TImplementation" /> to the specified
    ///     <see cref="IServiceCollection" />.
    /// </summary>
    /// <typeparam name="TService1">The first type of the service to add.</typeparam>
    /// <typeparam name="TService2">The second type of the service to add.</typeparam>
    /// <typeparam name="TService3">The third type of the service to add.</typeparam>
    /// <typeparam name="TImplementation">The type of the implementation to use.</typeparam>
    /// <param name="services">The <see cref="IServiceCollection" /> to add the service to.</param>
    /// <returns>A reference to this instance after the operation has completed.</returns>
    /// <remarks>All service registrations will share the same instance of the implementation type within a scope.</remarks>
    /// <seealso cref="ServiceLifetime.Scoped" />
    public static IServiceCollection AddScoped<TService1, TService2, TService3,
        #if NET8_0_OR_GREATER
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
        #endif
        TImplementation>(this IServiceCollection services)
        where TService1 : class
        where TService2 : class
        where TService3 : class
        where TImplementation : class, TService1, TService2, TService3 =>
        services
            .AddScoped<TImplementation>()
            .AddScoped<TService1, TImplementation>(serviceProvider =>
                serviceProvider.GetRequiredService<TImplementation>())
            .AddScoped<TService2, TImplementation>(serviceProvider =>
                serviceProvider.GetRequiredService<TImplementation>())
            .AddScoped<TService3, TImplementation>(serviceProvider =>
                serviceProvider.GetRequiredService<TImplementation>());

    /// <summary>
    ///     Adds a scoped service of the types specified in <typeparamref name="TService1" />,
    ///     <typeparamref name="TService2" />,
    ///     <typeparamref name="TService3" />, <typeparamref name="TService4" />
    ///     with an implementation type specified in <typeparamref name="TImplementation" /> to the specified
    ///     <see cref="IServiceCollection" />.
    /// </summary>
    /// <typeparam name="TService1">The first type of the service to add.</typeparam>
    /// <typeparam name="TService2">The second type of the service to add.</typeparam>
    /// <typeparam name="TService3">The third type of the service to add.</typeparam>
    /// <typeparam name="TService4">The fourth type of the service to add.</typeparam>
    /// <typeparam name="TImplementation">The type of the implementation to use.</typeparam>
    /// <param name="services">The <see cref="IServiceCollection" /> to add the service to.</param>
    /// <returns>A reference to this instance after the operation has completed.</returns>
    /// <remarks>All service registrations will share the same instance of the implementation type within a scope.</remarks>
    /// <seealso cref="ServiceLifetime.Scoped" />
    public static IServiceCollection AddScoped<TService1, TService2, TService3, TService4,
        #if NET8_0_OR_GREATER
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
        #endif
        TImplementation>(this IServiceCollection services)
        where TService1 : class
        where TService2 : class
        where TService3 : class
        where TService4 : class
        where TImplementation : class, TService1, TService2, TService3, TService4 =>
        services
            .AddScoped<TImplementation>()
            .AddScoped<TService1, TImplementation>(serviceProvider =>
                serviceProvider.GetRequiredService<TImplementation>())
            .AddScoped<TService2, TImplementation>(serviceProvider =>
                serviceProvider.GetRequiredService<TImplementation>())
            .AddScoped<TService3, TImplementation>(serviceProvider =>
                serviceProvider.GetRequiredService<TImplementation>())
            .AddScoped<TService4, TImplementation>(serviceProvider =>
                serviceProvider.GetRequiredService<TImplementation>());

    /// <summary>
    ///     Adds a scoped service of the types specified in <typeparamref name="TService1" />,
    ///     <typeparamref name="TService2" />,
    ///     <typeparamref name="TService3" />, <typeparamref name="TService4" />, <typeparamref name="TService5" />
    ///     with an implementation type specified in <typeparamref name="TImplementation" /> to the specified
    ///     <see cref="IServiceCollection" />.
    /// </summary>
    /// <typeparam name="TService1">The first type of the service to add.</typeparam>
    /// <typeparam name="TService2">The second type of the service to add.</typeparam>
    /// <typeparam name="TService3">The third type of the service to add.</typeparam>
    /// <typeparam name="TService4">The fourth type of the service to add.</typeparam>
    /// <typeparam name="TService5">The fifth type of the service to add.</typeparam>
    /// <typeparam name="TImplementation">The type of the implementation to use.</typeparam>
    /// <param name="services">The <see cref="IServiceCollection" /> to add the service to.</param>
    /// <returns>A reference to this instance after the operation has completed.</returns>
    /// <remarks>All service registrations will share the same instance of the implementation type within a scope.</remarks>
    /// <seealso cref="ServiceLifetime.Scoped" />
    public static IServiceCollection AddScoped<TService1, TService2, TService3, TService4, TService5,
        #if NET8_0_OR_GREATER
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
        #endif
        TImplementation>(this IServiceCollection services)
        where TService1 : class
        where TService2 : class
        where TService3 : class
        where TService4 : class
        where TService5 : class
        where TImplementation : class, TService1, TService2, TService3, TService4, TService5 =>
        services
            .AddScoped<TImplementation>()
            .AddScoped<TService1, TImplementation>(serviceProvider =>
                serviceProvider.GetRequiredService<TImplementation>())
            .AddScoped<TService2, TImplementation>(serviceProvider =>
                serviceProvider.GetRequiredService<TImplementation>())
            .AddScoped<TService3, TImplementation>(serviceProvider =>
                serviceProvider.GetRequiredService<TImplementation>())
            .AddScoped<TService4, TImplementation>(serviceProvider =>
                serviceProvider.GetRequiredService<TImplementation>())
            .AddScoped<TService5, TImplementation>(serviceProvider =>
                serviceProvider.GetRequiredService<TImplementation>());

    /// <summary>
    ///     Adds a hosted service of the types specified in <typeparamref name="TService" />, with an
    ///     implementation type specified in <typeparamref name="TImplementation" /> to the specified
    ///     <see cref="IServiceCollection" />.
    /// </summary>
    /// <typeparam name="TService">The type of the service to add.</typeparam>
    /// <typeparam name="TImplementation">The type of the implementation to use.</typeparam>
    /// <param name="serviceCollection">The <see cref="IServiceCollection" /> to add the service to.</param>
    /// <returns>A reference to this instance after the operation has completed.</returns>
    /// <remarks>
    ///     <typeparamref name="TImplementation" /> is registered as a singleton and as a hosted service.
    ///     Every service type and the hosted service resolve to the same shared instance, allowing other components
    ///     to interact with the running hosted service through its service interfaces.
    /// </remarks>
    /// <seealso cref="ServiceLifetime.Singleton" />
    public static IServiceCollection AddHostedService<TService,
        #if NET8_0_OR_GREATER
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
        #endif
        TImplementation>(this IServiceCollection serviceCollection)
        where TService : class
        where TImplementation : class, TService, IHostedService =>
        serviceCollection
            .AddSingleton<TImplementation>()
            .AddSingleton<TService>(serviceProvider => serviceProvider.GetRequiredService<TImplementation>())
            .AddHostedService(serviceProvider => serviceProvider.GetRequiredService<TImplementation>());

    /// <summary>
    ///     Adds a hosted service of the types specified in <typeparamref name="TService1" />,
    ///     <typeparamref name="TService2" />, with an
    ///     implementation type specified in <typeparamref name="TImplementation" /> to the specified
    ///     <see cref="IServiceCollection" />.
    /// </summary>
    /// <typeparam name="TService1">The first type of the service to add.</typeparam>
    /// <typeparam name="TService2">The second type of the service to add.</typeparam>
    /// <typeparam name="TImplementation">The type of the implementation to use.</typeparam>
    /// <param name="serviceCollection">The <see cref="IServiceCollection" /> to add the service to.</param>
    /// <returns>A reference to this instance after the operation has completed.</returns>
    /// <remarks>
    ///     <typeparamref name="TImplementation" /> is registered as a singleton and as a hosted service.
    ///     Every service type and the hosted service resolve to the same shared instance, allowing other components
    ///     to interact with the running hosted service through its service interfaces.
    /// </remarks>
    /// <seealso cref="ServiceLifetime.Singleton" />
    public static IServiceCollection AddHostedService<TService1, TService2,
        #if NET8_0_OR_GREATER
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
        #endif
        TImplementation>(this IServiceCollection serviceCollection)
        where TService1 : class
        where TService2 : class
        where TImplementation : class, TService1, TService2, IHostedService =>
        serviceCollection
            .AddSingleton<TImplementation>()
            .AddSingleton<TService1, TImplementation>(serviceProvider =>
                serviceProvider.GetRequiredService<TImplementation>())
            .AddSingleton<TService2, TImplementation>(serviceProvider =>
                serviceProvider.GetRequiredService<TImplementation>())
            .AddHostedService(serviceProvider => serviceProvider.GetRequiredService<TImplementation>());

    /// <summary>
    ///     Adds a hosted service of the types specified in <typeparamref name="TService1" />,
    ///     <typeparamref name="TService2" />,
    ///     <typeparamref name="TService3" />,
    ///     with an implementation type specified in <typeparamref name="TImplementation" /> to the specified
    ///     <see cref="IServiceCollection" />.
    /// </summary>
    /// <typeparam name="TService1">The first type of the service to add.</typeparam>
    /// <typeparam name="TService2">The second type of the service to add.</typeparam>
    /// <typeparam name="TService3">The third type of the service to add.</typeparam>
    /// <typeparam name="TImplementation">The type of the implementation to use.</typeparam>
    /// <param name="serviceCollection">The <see cref="IServiceCollection" /> to add the service to.</param>
    /// <returns>A reference to this instance after the operation has completed.</returns>
    /// <remarks>
    ///     <typeparamref name="TImplementation" /> is registered as a singleton and as a hosted service.
    ///     Every service type and the hosted service resolve to the same shared instance, allowing other components
    ///     to interact with the running hosted service through its service interfaces.
    /// </remarks>
    /// <seealso cref="ServiceLifetime.Singleton" />
    public static IServiceCollection AddHostedService<TService1, TService2, TService3,
        #if NET8_0_OR_GREATER
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
        #endif
        TImplementation>(this IServiceCollection serviceCollection)
        where TService1 : class
        where TService2 : class
        where TService3 : class
        where TImplementation : class, TService1, TService2, TService3, IHostedService =>
        serviceCollection
            .AddSingleton<TImplementation>()
            .AddSingleton<TService1, TImplementation>(serviceProvider =>
                serviceProvider.GetRequiredService<TImplementation>())
            .AddSingleton<TService2, TImplementation>(serviceProvider =>
                serviceProvider.GetRequiredService<TImplementation>())
            .AddSingleton<TService3, TImplementation>(serviceProvider =>
                serviceProvider.GetRequiredService<TImplementation>())
            .AddHostedService(serviceProvider => serviceProvider.GetRequiredService<TImplementation>());

    /// <summary>
    ///     Adds a hosted service of the types specified in <typeparamref name="TService1" />,
    ///     <typeparamref name="TService2" />,
    ///     <typeparamref name="TService3" />, <typeparamref name="TService4" />,
    ///     with an implementation type specified in <typeparamref name="TImplementation" /> to the specified
    ///     <see cref="IServiceCollection" />.
    /// </summary>
    /// <typeparam name="TService1">The first type of the service to add.</typeparam>
    /// <typeparam name="TService2">The second type of the service to add.</typeparam>
    /// <typeparam name="TService3">The third type of the service to add.</typeparam>
    /// <typeparam name="TService4">The fourth type of the service to add.</typeparam>
    /// <typeparam name="TImplementation">The type of the implementation to use.</typeparam>
    /// <param name="serviceCollection">The <see cref="IServiceCollection" /> to add the service to.</param>
    /// <returns>A reference to this instance after the operation has completed.</returns>
    /// <remarks>
    ///     <typeparamref name="TImplementation" /> is registered as a singleton and as a hosted service.
    ///     Every service type and the hosted service resolve to the same shared instance, allowing other components
    ///     to interact with the running hosted service through its service interfaces.
    /// </remarks>
    /// <seealso cref="ServiceLifetime.Singleton" />
    public static IServiceCollection AddHostedService<TService1, TService2, TService3, TService4,
        #if NET8_0_OR_GREATER
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
        #endif
        TImplementation>(this IServiceCollection serviceCollection)
        where TService1 : class
        where TService2 : class
        where TService3 : class
        where TService4 : class
        where TImplementation : class, TService1, TService2, TService3, TService4, IHostedService =>
        serviceCollection
            .AddSingleton<TImplementation>()
            .AddSingleton<TService1, TImplementation>(serviceProvider =>
                serviceProvider.GetRequiredService<TImplementation>())
            .AddSingleton<TService2, TImplementation>(serviceProvider =>
                serviceProvider.GetRequiredService<TImplementation>())
            .AddSingleton<TService3, TImplementation>(serviceProvider =>
                serviceProvider.GetRequiredService<TImplementation>())
            .AddSingleton<TService4, TImplementation>(serviceProvider =>
                serviceProvider.GetRequiredService<TImplementation>())
            .AddHostedService(serviceProvider => serviceProvider.GetRequiredService<TImplementation>());

    /// <summary>
    ///     Adds a hosted service of the types specified in <typeparamref name="TService1" />,
    ///     <typeparamref name="TService2" />,
    ///     <typeparamref name="TService3" />, <typeparamref name="TService4" />, <typeparamref name="TService5" />,
    ///     with an implementation type specified in <typeparamref name="TImplementation" /> to the specified
    ///     <see cref="IServiceCollection" />.
    /// </summary>
    /// <typeparam name="TService1">The first type of the service to add.</typeparam>
    /// <typeparam name="TService2">The second type of the service to add.</typeparam>
    /// <typeparam name="TService3">The third type of the service to add.</typeparam>
    /// <typeparam name="TService4">The fourth type of the service to add.</typeparam>
    /// <typeparam name="TService5">The fifth type of the service to add.</typeparam>
    /// <typeparam name="TImplementation">The type of the implementation to use.</typeparam>
    /// <param name="serviceCollection">The <see cref="IServiceCollection" /> to add the service to.</param>
    /// <returns>A reference to this instance after the operation has completed.</returns>
    /// <remarks>
    ///     <typeparamref name="TImplementation" /> is registered as a singleton and as a hosted service.
    ///     Every service type and the hosted service resolve to the same shared instance, allowing other components
    ///     to interact with the running hosted service through its service interfaces.
    /// </remarks>
    /// <seealso cref="ServiceLifetime.Singleton" />
    public static IServiceCollection AddHostedService<TService1, TService2, TService3, TService4, TService5,
        #if NET8_0_OR_GREATER
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
        #endif
        TImplementation>(this IServiceCollection serviceCollection)
        where TService1 : class
        where TService2 : class
        where TService3 : class
        where TService4 : class
        where TService5 : class
        where TImplementation : class, TService1, TService2, TService3, TService4, TService5, IHostedService =>
        serviceCollection
            .AddSingleton<TImplementation>()
            .AddSingleton<TService1, TImplementation>(serviceProvider =>
                serviceProvider.GetRequiredService<TImplementation>())
            .AddSingleton<TService2, TImplementation>(serviceProvider =>
                serviceProvider.GetRequiredService<TImplementation>())
            .AddSingleton<TService3, TImplementation>(serviceProvider =>
                serviceProvider.GetRequiredService<TImplementation>())
            .AddSingleton<TService4, TImplementation>(serviceProvider =>
                serviceProvider.GetRequiredService<TImplementation>())
            .AddSingleton<TService5, TImplementation>(serviceProvider =>
                serviceProvider.GetRequiredService<TImplementation>())
            .AddHostedService(serviceProvider => serviceProvider.GetRequiredService<TImplementation>());
}
