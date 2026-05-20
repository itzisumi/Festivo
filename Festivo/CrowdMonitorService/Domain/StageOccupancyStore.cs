using System.Collections.Concurrent;
using CrowdMonitorService.DTOs;

namespace CrowdMonitorService.Domain;

public class StageOccupancyStore
{
    
    // key = StageId
    private readonly ConcurrentDictionary<string, StageState> _stages = new();
    
    /// Liefert aktuellen Zustand einer Stage (oder Default)
    public (int Current, int Capacity) Get(string stageId)
    {
        var state = _stages.GetOrAdd(
            stageId,
            _ => new StageState(Capacity: 100, Current: 0)
        );

        return (state.Current, state.Capacity);
    }
    
    /// Erhöht Occupancy um 1 (EntryGranted)
    public (int Current, int Capacity) Increment(string stageId)
    {
        while (true)
        {
            var current = _stages.GetOrAdd(
                stageId,
                _ => new StageState(100, 0)
            );

            var updated = current with
            {
                Current = current.Current + 1
            };

            if (_stages.TryUpdate(stageId, updated, current))
                return (updated.Current, updated.Capacity);
        }
    }
    
    /// Verringert Occupancy um 1 (ExitGranted)
    /// Nie unter 0
    public (int Current, int Capacity) Decrement(string stageId)
    {
        while (true)
        {
            var current = _stages.GetOrAdd(
                stageId,
                _ => new StageState(100, 0)
            );

            var updated = current with
            {
                Current = Math.Max(0, current.Current - 1)
            };

            if (_stages.TryUpdate(stageId, updated, current))
                return (updated.Current, updated.Capacity);
        }
    }
    
    /// Konfiguriert Kapazität einer Stage
    public void ConfigureCapacity(string stageId, int capacity)
    {
        if (capacity <= 0)
        {
            throw new ArgumentException("Capacity must be > 0");
        }

        while (true)
        {
            var current = _stages.GetOrAdd(
                stageId,
                _ => new StageState(100, 0)
            );

            var updated = current with
            {
                Capacity = capacity
            };

            if (_stages.TryUpdate(stageId, updated, current))
            {
                return;
            }
        }
    }
}