using Beskar.Audit.Contracts.Interfaces;
using Beskar.Time.Contracts.Interfaces;
using Beskar.Time.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Beskar.Time.Audit;

/// <summary>
/// Dependency-injection extensions wiring <see cref="BeskarAuditTimeObserver"/> into <c>Beskar.Time</c>.
/// </summary>
public static class BeskarTimeAuditExtensions
{
   private static readonly Func<IServiceProvider, ITimeObserver> ForwardObserverFactory =
      static sp => sp.GetRequiredService<BeskarAuditTimeObserver>();

   extension(BeskarTimeBuilder builder)
   {
      /// <summary>Registers <see cref="BeskarAuditTimeObserver"/> idempotently so temporal anomalies and drift alerts are written to <c>Beskar.Audit</c>.</summary>
      public BeskarTimeBuilder UseBeskarAudit(bool recordInfoEvents = false)
      {
         ArgumentNullException.ThrowIfNull(builder);

         var hasForwardingObserver = false;

         for (var i = 0; i < builder.Services.Count; i++)
         {
            var descriptor = builder.Services[i];

            if (descriptor.ServiceType == typeof(ITimeObserver)
                && ReferenceEquals(descriptor.ImplementationFactory, ForwardObserverFactory))
            {
               hasForwardingObserver = true;
               break;
            }
         }

         builder.Services.Replace(ServiceDescriptor.Singleton(sp => new BeskarAuditTimeObserver(
            sp.GetRequiredService<IAuditRecorder>(),
            recordInfoEvents)));

         if (!hasForwardingObserver)
         {
            builder.Services.AddSingleton(ForwardObserverFactory);
         }

         return builder;
      }
   }
}
