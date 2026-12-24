namespace GamersCommunity.Core.Events;

/// <summary>
/// Published by the Platform microservice once a user deleted their account. Every game then erases what it holds
/// about them.
/// </summary>
/// <remarks>
/// Goes through the Platform's outbox: it is never lost, and a game that is down handles it when it comes back.
/// </remarks>
public sealed record UserDeletedEvent : IntegrationEvent
{
    public override string Type => IntegrationEventTypes.UserDeleted;

    /// <summary>Public id the user had on the Platform (<c>IGamePlayer.PlatformUserPublicId</c>).</summary>
    public Guid UserPublicId { get; init; }

    /// <summary>Account the user signed in with (<c>IGamePlayer.IdKeycloak</c>).</summary>
    public Guid AccountId { get; init; }
}
