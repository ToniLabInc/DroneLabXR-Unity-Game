using System.Collections.Generic;

public interface ITelemetryProvider
{
    /// <summary>
    /// Returns a dictionary of key-value pairs representing custom mission telemetry.
    /// This dictionary will be serialized as JSON and attached to the 'event_data' telemetry payload.
    /// </summary>
    Dictionary<string, object> GetTelemetryData();
}
