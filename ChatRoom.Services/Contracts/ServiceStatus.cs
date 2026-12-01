namespace ChatRoom.Services.Contracts
{
    public enum ServiceStatus
    {
        Success,
        NotFound,
        Forbidden,
        AlreadyMember,
        OwnerCannotBeRemoved
    }
}
