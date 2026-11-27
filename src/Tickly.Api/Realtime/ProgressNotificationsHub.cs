using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Tickly.Api.Realtime;

[Authorize]
public sealed class ProgressNotificationsHub : Hub;

public sealed record ProgressChangedMessage(int Points, int Level, int Difference);