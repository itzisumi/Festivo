using CloudNative.CloudEvents;
using Shared.Contracts.Events;

namespace Shared.Messaging;

public static class CloudEventFactory
{
    public static CloudEvent Create<T>(
        string type,
        string sourceService,
        string subject,
        T data)
        where T : notnull
    {
        if (string.IsNullOrWhiteSpace(type))
            throw new ArgumentException("Event type must be set", nameof(type));

        if (string.IsNullOrWhiteSpace(sourceService))
            throw new ArgumentException("Source service must be set", nameof(sourceService));
        
        var cleanedData = RemoveSystemType(data);

        return new CloudEvent
        {
            Id = Guid.NewGuid().ToString(),
            Type = type,
            Source = new Uri($"urn:festivo:{sourceService}"),
            Time = DateTimeOffset.UtcNow,
            Subject = subject,
            DataContentType = "application/json",
            Data = cleanedData
        };
    }

    private static T RemoveSystemType<T>(T data)
    {
        
        if (data is Type typeData)
        {
            return (T)(object)typeData.FullName;
        }

        return data;
    }


}