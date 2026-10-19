using System.Collections.Generic;

/// <summary>
/// Contract implemented by mission managers and drone systems that emit domain-specific telemetry
/// to the real-time WebSocket telemetry dispatcher.
/// </summary>
public interface ITelemetryProvider
{
    /// <summary>
    /// Returns a dictionary of key-value pairs representing custom mission telemetry.
    /// This dictionary is serialized into JSON and embedded inside the <c>event_data</c> telemetry payload.
    /// </summary>
    /// <returns>A dictionary containing mission telemetry keys and serializable metric values.</returns>
    Dictionary<string, object> GetTelemetryData();
}
