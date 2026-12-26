namespace OpenPKO.Client.Messages.Play.Data
{
    public enum ActionFailureReason
    {
        Forbidden = 0,
        AlreadyActing = 1,
        BadPath = 2,
        CannotMove = 3,
        NoSkill = 4,
        NoTarget = 5,
        SkillMismatch = 7,
    }
}
