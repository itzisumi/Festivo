using System.Text.Json;
using CloudNative.CloudEvents;
using CloudNative.CloudEvents.SystemTextJson;

namespace Shared.Messaging;

/// <summary>
/// Canonical CloudEvent serialization using CloudEvents JSON formatter.
/// </summary>
public static class CloudEventJson
{
    private static readonly JsonEventFormatter Formatter = new();

    public static byte[] Serialize(CloudEvent cloudEvent)
    {
        if (cloudEvent == null)
            throw new ArgumentNullException(nameof(cloudEvent));

        // EncodeStructuredModeMessage returns ReadOnlyMemory<byte>
        return Formatter
            .EncodeStructuredModeMessage(cloudEvent, out _)
            .ToArray();
    }

    public static CloudEvent Deserialize(byte[] body)
    {
        if (body == null || body.Length == 0)
            throw new ArgumentException("Message body is empty");

        return Formatter.DecodeStructuredModeMessage(
            body,
            null,
            null
        );
    }

    public static T GetData<T>(CloudEvent cloudEvent)
    {
        if (cloudEvent.Data is not JsonElement json)
            throw new InvalidOperationException("CloudEvent.Data is not JSON");

        var result = json.Deserialize<T>();

        if (result == null)
            throw new InvalidOperationException(
                $"Could not deserialize CloudEvent data to {typeof(T).Name}");

        return result;
    }
}