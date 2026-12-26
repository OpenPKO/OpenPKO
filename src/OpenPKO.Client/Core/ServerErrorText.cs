using OpenPKO.Client.Messages;

namespace OpenPKO.Client.Core;

public static class ServerErrorText
{
    public static string ToKey(ServerErrorCode code)
    {
        return code switch
        {
            ServerErrorCode.GateLineError => "error.server.gate-line-error",
            ServerErrorCode.NotSelectingCharacter => "error.server.not-selecting-character",
            ServerErrorCode.NotPlaying => "error.server.not-playing",
            ServerErrorCode.MapNotReached => "error.server.map-not-reached",
            ServerErrorCode.ServerFull => "error.server.server-full",
            ServerErrorCode.VersionMismatch => "error.server.version-mismatch",
            ServerErrorCode.EnterFailed => "error.server.enter-failed",
            ServerErrorCode.EnterPositionIllegal => "error.server.enter-position-illegal",
            ServerErrorCode.GroupServerLinkError => "error.server.group-server-link-error",
            ServerErrorCode.InvalidData => "error.server.invalid-data",
            ServerErrorCode.AccountServerFailure => "error.server.account-server-failure",
            ServerErrorCode.InvalidCharacter => "error.server.invalid-character",
            ServerErrorCode.TooManyCharacters => "error.server.too-many-characters",
            ServerErrorCode.CharacterNameTaken => "error.server.character-name-taken",
            ServerErrorCode.InvalidBirthplace => "error.server.invalid-birthplace",
            ServerErrorCode.CharacterNameTooLong => "error.server.character-name-too-long",
            ServerErrorCode.InvalidCharacterName => "error.server.invalid-character-name",
            ServerErrorCode.GuildLeader => "error.server.guild-leader",
            ServerErrorCode.ServerBusy => "error.server.server-busy",
            ServerErrorCode.WrongSecurityCode => "error.server.wrong-security-code",
            ServerErrorCode.CharacterOnline => "error.server.character-online",
            ServerErrorCode.BadBoy => "error.server.bad-boy",
            ServerErrorCode.InvalidAccount => "error.server.invalid-account",
            ServerErrorCode.WrongPassword => "error.server.wrong-password",
            ServerErrorCode.ActivationFailed => "error.server.activation-failed",
            ServerErrorCode.AccountLogged => "error.server.account-logged",
            ServerErrorCode.LogoutSaving => "error.server.logout-saving",
            ServerErrorCode.BannedAccount => "error.server.banned-account",
            ServerErrorCode.GroupServerLogged => "error.server.group-server-logged",
            ServerErrorCode.GroupServerAuthenticationFailed => "error.server.group-server-authentication-failed",
            ServerErrorCode.AccountOnline => "error.server.account-online",
            ServerErrorCode.CharacterSaving => "error.server.character-saving",
            ServerErrorCode.LoggedTwice => "error.server.logged-twice",
            ServerErrorCode.GroupServerDisconnected => "error.server.group-server-disconnected",
            ServerErrorCode.UnknownCommand => "error.server.unknown-command",
            ServerErrorCode.LocalStoreError => "error.server.local-store-error",
            ServerErrorCode.ExpiredAccount => "error.server.expired-account",
            _ => "error.server.unknown"
        };
    }
}
