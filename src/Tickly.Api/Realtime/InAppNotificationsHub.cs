using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Tickly.Api.Realtime;

[Authorize]
public sealed class InAppNotificationsHub : Hub;