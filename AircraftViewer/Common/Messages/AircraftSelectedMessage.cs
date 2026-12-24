using AircraftViewer.Common;
using CommunityToolkit.Mvvm.Messaging.Messages;

namespace AircraftViewer.Common.Messages;

/// <summary>
/// Sent when the user picks an aircraft, on the map or in the list, or closes
/// its card (null). The map, the list and the flight card all follow this
/// message, so none of them needs a reference to the others.
/// </summary>
public sealed class AircraftSelectedMessage(Aircraft? aircraft) : ValueChangedMessage<Aircraft?>(aircraft);