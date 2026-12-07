// <copyright file="Strings.Designer.cs" company="MU Dynasty">
// Part of MU Dynasty. See the repository root for license information.
// </copyright>

namespace MuDynasty.Launcher.App.Resources;

using System.Resources;

/// <summary>
/// The texts of the player, from Strings.resx. Written by hand in the shape of a designer file because the
/// command line build does not generate it; a test keeps the properties and the resource keys equal.
/// </summary>
public static class Strings
{
    /// <summary>Gets the resource manager of the texts.</summary>
    public static ResourceManager ResourceManager { get; } = new(typeof(Strings).FullName!, typeof(Strings).Assembly);

    /// <summary>Gets the text WindowTitle.</summary>
    public static string WindowTitle => Get(nameof(WindowTitle));

    /// <summary>Gets the text LauncherName.</summary>
    public static string LauncherName => Get(nameof(LauncherName));

    /// <summary>Gets the text LogoName.</summary>
    public static string LogoName => Get(nameof(LogoName));

    /// <summary>Gets the text Title.</summary>
    public static string Title => Get(nameof(Title));

    /// <summary>Gets the text Minimize.</summary>
    public static string Minimize => Get(nameof(Minimize));

    /// <summary>Gets the text Close.</summary>
    public static string Close => Get(nameof(Close));

    /// <summary>Gets the text Progress.</summary>
    public static string Progress => Get(nameof(Progress));

    /// <summary>Gets the text ViewDetails.</summary>
    public static string ViewDetails => Get(nameof(ViewDetails));

    /// <summary>Gets the text FooterSettings.</summary>
    public static string FooterSettings => Get(nameof(FooterSettings));

    /// <summary>Gets the text FooterRepair.</summary>
    public static string FooterRepair => Get(nameof(FooterRepair));

    /// <summary>Gets the text FooterWeb.</summary>
    public static string FooterWeb => Get(nameof(FooterWeb));

    /// <summary>Gets the text FooterDiscord.</summary>
    public static string FooterDiscord => Get(nameof(FooterDiscord));

    /// <summary>Gets the text ButtonStarting.</summary>
    public static string ButtonStarting => Get(nameof(ButtonStarting));

    /// <summary>Gets the text ButtonInstall.</summary>
    public static string ButtonInstall => Get(nameof(ButtonInstall));

    /// <summary>Gets the text ButtonChecking.</summary>
    public static string ButtonChecking => Get(nameof(ButtonChecking));

    /// <summary>Gets the text ButtonVerifying.</summary>
    public static string ButtonVerifying => Get(nameof(ButtonVerifying));

    /// <summary>Gets the text ButtonPause.</summary>
    public static string ButtonPause => Get(nameof(ButtonPause));

    /// <summary>Gets the text ButtonResume.</summary>
    public static string ButtonResume => Get(nameof(ButtonResume));

    /// <summary>Gets the text ButtonApplying.</summary>
    public static string ButtonApplying => Get(nameof(ButtonApplying));

    /// <summary>Gets the text ButtonUpdate.</summary>
    public static string ButtonUpdate => Get(nameof(ButtonUpdate));

    /// <summary>Gets the text ButtonPlay.</summary>
    public static string ButtonPlay => Get(nameof(ButtonPlay));

    /// <summary>Gets the text ButtonPlaying.</summary>
    public static string ButtonPlaying => Get(nameof(ButtonPlaying));

    /// <summary>Gets the text ButtonReview.</summary>
    public static string ButtonReview => Get(nameof(ButtonReview));

    /// <summary>Gets the text ButtonUpdateLauncher.</summary>
    public static string ButtonUpdateLauncher => Get(nameof(ButtonUpdateLauncher));

    /// <summary>Gets the text ButtonRetry.</summary>
    public static string ButtonRetry => Get(nameof(ButtonRetry));

    /// <summary>Gets the text TextStarting.</summary>
    public static string TextStarting => Get(nameof(TextStarting));

    /// <summary>Gets the text TextNotInstalled.</summary>
    public static string TextNotInstalled => Get(nameof(TextNotInstalled));

    /// <summary>Gets the text TextChecking.</summary>
    public static string TextChecking => Get(nameof(TextChecking));

    /// <summary>Gets the text TextVerifying.</summary>
    public static string TextVerifying => Get(nameof(TextVerifying));

    /// <summary>Gets the text TextVerifyingUnknown.</summary>
    public static string TextVerifyingUnknown => Get(nameof(TextVerifyingUnknown));

    /// <summary>Gets the text TextDownloadingVersion.</summary>
    public static string TextDownloadingVersion => Get(nameof(TextDownloadingVersion));

    /// <summary>Gets the text TextDownloading.</summary>
    public static string TextDownloading => Get(nameof(TextDownloading));

    /// <summary>Gets the text TextFiles.</summary>
    public static string TextFiles => Get(nameof(TextFiles));

    /// <summary>Gets the text TextPaused.</summary>
    public static string TextPaused => Get(nameof(TextPaused));

    /// <summary>Gets the text TextRemaining.</summary>
    public static string TextRemaining => Get(nameof(TextRemaining));

    /// <summary>Gets the text TextApplying.</summary>
    public static string TextApplying => Get(nameof(TextApplying));

    /// <summary>Gets the text TextApplyingVerify.</summary>
    public static string TextApplyingVerify => Get(nameof(TextApplyingVerify));

    /// <summary>Gets the text TextApplyingFiles.</summary>
    public static string TextApplyingFiles => Get(nameof(TextApplyingFiles));

    /// <summary>Gets the text TextUpdateAvailable.</summary>
    public static string TextUpdateAvailable => Get(nameof(TextUpdateAvailable));

    /// <summary>Gets the text TextYouHave.</summary>
    public static string TextYouHave => Get(nameof(TextYouHave));

    /// <summary>Gets the text TextRepairNeeded.</summary>
    public static string TextRepairNeeded => Get(nameof(TextRepairNeeded));

    /// <summary>Gets the text TextReady.</summary>
    public static string TextReady => Get(nameof(TextReady));

    /// <summary>Gets the text TextVersion.</summary>
    public static string TextVersion => Get(nameof(TextVersion));

    /// <summary>Gets the text TextRepairedOne.</summary>
    public static string TextRepairedOne => Get(nameof(TextRepairedOne));

    /// <summary>Gets the text TextRepairedMany.</summary>
    public static string TextRepairedMany => Get(nameof(TextRepairedMany));

    /// <summary>Gets the text TextPlaying.</summary>
    public static string TextPlaying => Get(nameof(TextPlaying));

    /// <summary>Gets the text TextLauncherOutdatedVersion.</summary>
    public static string TextLauncherOutdatedVersion => Get(nameof(TextLauncherOutdatedVersion));

    /// <summary>Gets the text TextLauncherOutdated.</summary>
    public static string TextLauncherOutdated => Get(nameof(TextLauncherOutdated));

    /// <summary>Gets the text MessageExtraFilesOne.</summary>
    public static string MessageExtraFilesOne => Get(nameof(MessageExtraFilesOne));

    /// <summary>Gets the text MessageExtraFilesMany.</summary>
    public static string MessageExtraFilesMany => Get(nameof(MessageExtraFilesMany));

    /// <summary>Gets the text MessageProcess.</summary>
    public static string MessageProcess => Get(nameof(MessageProcess));

    /// <summary>Gets the text MessageProcessUnknown.</summary>
    public static string MessageProcessUnknown => Get(nameof(MessageProcessUnknown));

    /// <summary>Gets the text MessageMaintenance.</summary>
    public static string MessageMaintenance => Get(nameof(MessageMaintenance));

    /// <summary>Gets the text MessageOffline.</summary>
    public static string MessageOffline => Get(nameof(MessageOffline));

    /// <summary>Gets the text ServerOnline.</summary>
    public static string ServerOnline => Get(nameof(ServerOnline));

    /// <summary>Gets the text ServerOffline.</summary>
    public static string ServerOffline => Get(nameof(ServerOffline));

    /// <summary>Gets the text ServerMaintenance.</summary>
    public static string ServerMaintenance => Get(nameof(ServerMaintenance));

    /// <summary>Gets the text ServerUnknown.</summary>
    public static string ServerUnknown => Get(nameof(ServerUnknown));

    /// <summary>Gets the text ServerPlayersOne.</summary>
    public static string ServerPlayersOne => Get(nameof(ServerPlayersOne));

    /// <summary>Gets the text ServerPlayersMany.</summary>
    public static string ServerPlayersMany => Get(nameof(ServerPlayersMany));

    /// <summary>Gets the text Versions.</summary>
    public static string Versions => Get(nameof(Versions));

    /// <summary>Gets the text ClientNotInstalled.</summary>
    public static string ClientNotInstalled => Get(nameof(ClientNotInstalled));

    /// <summary>Gets the text ClientUnknown.</summary>
    public static string ClientUnknown => Get(nameof(ClientUnknown));

    /// <summary>Gets the text ErrorNoTrustedKeys.</summary>
    public static string ErrorNoTrustedKeys => Get(nameof(ErrorNoTrustedKeys));

    /// <summary>Gets the text ErrorManifestUnavailable.</summary>
    public static string ErrorManifestUnavailable => Get(nameof(ErrorManifestUnavailable));

    /// <summary>Gets the text ErrorManifestRejected.</summary>
    public static string ErrorManifestRejected => Get(nameof(ErrorManifestRejected));

    /// <summary>Gets the text ErrorClockSkew.</summary>
    public static string ErrorClockSkew => Get(nameof(ErrorClockSkew));

    /// <summary>Gets the text ErrorInsufficientDiskSpace.</summary>
    public static string ErrorInsufficientDiskSpace => Get(nameof(ErrorInsufficientDiskSpace));

    /// <summary>Gets the text ErrorDownloadFailed.</summary>
    public static string ErrorDownloadFailed => Get(nameof(ErrorDownloadFailed));

    /// <summary>Gets the text ErrorApplyFailed.</summary>
    public static string ErrorApplyFailed => Get(nameof(ErrorApplyFailed));

    /// <summary>Gets the text ErrorGameRunning.</summary>
    public static string ErrorGameRunning => Get(nameof(ErrorGameRunning));

    /// <summary>Gets the text ErrorExecutableMismatch.</summary>
    public static string ErrorExecutableMismatch => Get(nameof(ErrorExecutableMismatch));

    /// <summary>Gets the text ErrorLaunchFailed.</summary>
    public static string ErrorLaunchFailed => Get(nameof(ErrorLaunchFailed));

    /// <summary>Gets the text ErrorUnsafeInstallPath.</summary>
    public static string ErrorUnsafeInstallPath => Get(nameof(ErrorUnsafeInstallPath));

    /// <summary>Gets the text ErrorUnexpected.</summary>
    public static string ErrorUnexpected => Get(nameof(ErrorUnexpected));

    /// <summary>Gets the text SettingsTitle.</summary>
    public static string SettingsTitle => Get(nameof(SettingsTitle));

    /// <summary>Gets the text SettingsGame.</summary>
    public static string SettingsGame => Get(nameof(SettingsGame));

    /// <summary>Gets the text SettingsLauncher.</summary>
    public static string SettingsLauncher => Get(nameof(SettingsLauncher));

    /// <summary>Gets the text SettingsResolution.</summary>
    public static string SettingsResolution => Get(nameof(SettingsResolution));

    /// <summary>Gets the text SettingsScreen.</summary>
    public static string SettingsScreen => Get(nameof(SettingsScreen));

    /// <summary>Gets the text SettingsWindowed.</summary>
    public static string SettingsWindowed => Get(nameof(SettingsWindowed));

    /// <summary>Gets the text SettingsFullScreen.</summary>
    public static string SettingsFullScreen => Get(nameof(SettingsFullScreen));

    /// <summary>Gets the text SettingsLanguage.</summary>
    public static string SettingsLanguage => Get(nameof(SettingsLanguage));

    /// <summary>Gets the text SettingsSound.</summary>
    public static string SettingsSound => Get(nameof(SettingsSound));

    /// <summary>Gets the text SettingsMusic.</summary>
    public static string SettingsMusic => Get(nameof(SettingsMusic));

    /// <summary>Gets the text SettingsFolder.</summary>
    public static string SettingsFolder => Get(nameof(SettingsFolder));

    /// <summary>Gets the text SettingsChangeFolder.</summary>
    public static string SettingsChangeFolder => Get(nameof(SettingsChangeFolder));

    /// <summary>Gets the text SettingsSpeed.</summary>
    public static string SettingsSpeed => Get(nameof(SettingsSpeed));

    /// <summary>Gets the text SettingsNoLimit.</summary>
    public static string SettingsNoLimit => Get(nameof(SettingsNoLimit));

    /// <summary>Gets the text SettingsAnimations.</summary>
    public static string SettingsAnimations => Get(nameof(SettingsAnimations));

    /// <summary>Gets the text SettingsOpenLogs.</summary>
    public static string SettingsOpenLogs => Get(nameof(SettingsOpenLogs));

    /// <summary>Gets the text SettingsHint.</summary>
    public static string SettingsHint => Get(nameof(SettingsHint));

    /// <summary>Gets the text SettingsGameUnavailable.</summary>
    public static string SettingsGameUnavailable => Get(nameof(SettingsGameUnavailable));

    /// <summary>Gets the text SettingsSaveFailed.</summary>
    public static string SettingsSaveFailed => Get(nameof(SettingsSaveFailed));

    /// <summary>Gets the text SettingsReadFailed.</summary>
    public static string SettingsReadFailed => Get(nameof(SettingsReadFailed));

    /// <summary>Gets the text OpenFolderFailed.</summary>
    public static string OpenFolderFailed => Get(nameof(OpenFolderFailed));

    /// <summary>Gets the text Cancel.</summary>
    public static string Cancel => Get(nameof(Cancel));

    /// <summary>Gets the text Save.</summary>
    public static string Save => Get(nameof(Save));

    /// <summary>Gets the text LanguageSpanish.</summary>
    public static string LanguageSpanish => Get(nameof(LanguageSpanish));

    /// <summary>Gets the text LanguageEnglish.</summary>
    public static string LanguageEnglish => Get(nameof(LanguageEnglish));

    /// <summary>Gets the text LanguagePortuguese.</summary>
    public static string LanguagePortuguese => Get(nameof(LanguagePortuguese));

    /// <summary>Gets the text Resolution.</summary>
    public static string Resolution => Get(nameof(Resolution));

    /// <summary>Gets the text SpeedLimit.</summary>
    public static string SpeedLimit => Get(nameof(SpeedLimit));

    /// <summary>Gets the text Percent.</summary>
    public static string Percent => Get(nameof(Percent));

    /// <summary>Gets the text ReviewTitle.</summary>
    public static string ReviewTitle => Get(nameof(ReviewTitle));

    /// <summary>Gets the text ReviewProcessesTitle.</summary>
    public static string ReviewProcessesTitle => Get(nameof(ReviewProcessesTitle));

    /// <summary>Gets the text ReviewLead.</summary>
    public static string ReviewLead => Get(nameof(ReviewLead));

    /// <summary>Gets the text ReviewProcessLead.</summary>
    public static string ReviewProcessLead => Get(nameof(ReviewProcessLead));

    /// <summary>Gets the text ReviewEmpty.</summary>
    public static string ReviewEmpty => Get(nameof(ReviewEmpty));

    /// <summary>Gets the text ReviewHint.</summary>
    public static string ReviewHint => Get(nameof(ReviewHint));

    /// <summary>Gets the text ReviewDelete.</summary>
    public static string ReviewDelete => Get(nameof(ReviewDelete));

    /// <summary>Gets the text ReviewDeleteName.</summary>
    public static string ReviewDeleteName => Get(nameof(ReviewDeleteName));

    /// <summary>Gets the text ReviewDeleteAll.</summary>
    public static string ReviewDeleteAll => Get(nameof(ReviewDeleteAll));

    /// <summary>Gets the text ReviewRecheck.</summary>
    public static string ReviewRecheck => Get(nameof(ReviewRecheck));

    /// <summary>Gets the text ReviewConfirmTitle.</summary>
    public static string ReviewConfirmTitle => Get(nameof(ReviewConfirmTitle));

    /// <summary>Gets the text ReviewConfirmOne.</summary>
    public static string ReviewConfirmOne => Get(nameof(ReviewConfirmOne));

    /// <summary>Gets the text ReviewConfirmMany.</summary>
    public static string ReviewConfirmMany => Get(nameof(ReviewConfirmMany));

    /// <summary>Gets the text ReviewDeleteFailed.</summary>
    public static string ReviewDeleteFailed => Get(nameof(ReviewDeleteFailed));

    /// <summary>Gets the text ReviewFailed.</summary>
    public static string ReviewFailed => Get(nameof(ReviewFailed));

    /// <summary>Gets the text TagBlocking.</summary>
    public static string TagBlocking => Get(nameof(TagBlocking));

    /// <summary>Gets the text TagQuarantine.</summary>
    public static string TagQuarantine => Get(nameof(TagQuarantine));

    /// <summary>Gets the text TagWarning.</summary>
    public static string TagWarning => Get(nameof(TagWarning));

    /// <summary>Gets the text TagProcess.</summary>
    public static string TagProcess => Get(nameof(TagProcess));

    /// <summary>Gets the text ReasonAllowed.</summary>
    public static string ReasonAllowed => Get(nameof(ReasonAllowed));

    /// <summary>Gets the text ReasonBlockedPattern.</summary>
    public static string ReasonBlockedPattern => Get(nameof(ReasonBlockedPattern));

    /// <summary>Gets the text ReasonPortableExecutable.</summary>
    public static string ReasonPortableExecutable => Get(nameof(ReasonPortableExecutable));

    /// <summary>Gets the text ReasonDllRedirection.</summary>
    public static string ReasonDllRedirection => Get(nameof(ReasonDllRedirection));

    /// <summary>Gets the text ReasonAlternateDataStream.</summary>
    public static string ReasonAlternateDataStream => Get(nameof(ReasonAlternateDataStream));

    /// <summary>Gets the text ReasonReparsePoint.</summary>
    public static string ReasonReparsePoint => Get(nameof(ReasonReparsePoint));

    /// <summary>Gets the text ReasonUnlistedData.</summary>
    public static string ReasonUnlistedData => Get(nameof(ReasonUnlistedData));

    /// <summary>Gets the text ReasonCaseSensitiveDirectory.</summary>
    public static string ReasonCaseSensitiveDirectory => Get(nameof(ReasonCaseSensitiveDirectory));

    /// <summary>Gets the text ReasonUnknown.</summary>
    public static string ReasonUnknown => Get(nameof(ReasonUnknown));

    /// <summary>Gets the text ProcessWhy.</summary>
    public static string ProcessWhy => Get(nameof(ProcessWhy));

    /// <summary>Gets the text GameFolder.</summary>
    public static string GameFolder => Get(nameof(GameFolder));

    /// <summary>Gets the text GameFolderPrefix.</summary>
    public static string GameFolderPrefix => Get(nameof(GameFolderPrefix));

    /// <summary>Gets the text DetailsTitle.</summary>
    public static string DetailsTitle => Get(nameof(DetailsTitle));

    /// <summary>Gets the text DetailsClose.</summary>
    public static string DetailsClose => Get(nameof(DetailsClose));

    /// <summary>Gets the text DetailsCode.</summary>
    public static string DetailsCode => Get(nameof(DetailsCode));

    /// <summary>Gets the text DetailsVersion.</summary>
    public static string DetailsVersion => Get(nameof(DetailsVersion));

    /// <summary>Gets the text DetailsLauncher.</summary>
    public static string DetailsLauncher => Get(nameof(DetailsLauncher));

    /// <summary>Gets the text DetailsArgument.</summary>
    public static string DetailsArgument => Get(nameof(DetailsArgument));

    /// <summary>Gets the text DetailsDetail.</summary>
    public static string DetailsDetail => Get(nameof(DetailsDetail));

    /// <summary>Gets the text DetailsDate.</summary>
    public static string DetailsDate => Get(nameof(DetailsDate));

    /// <summary>Gets the text DetailsCopy.</summary>
    public static string DetailsCopy => Get(nameof(DetailsCopy));

    /// <summary>Gets the text DetailsCopied.</summary>
    public static string DetailsCopied => Get(nameof(DetailsCopied));

    /// <summary>Gets the text DetailsCopyFailed.</summary>
    public static string DetailsCopyFailed => Get(nameof(DetailsCopyFailed));

    /// <summary>Gets the text Kilobytes.</summary>
    public static string Kilobytes => Get(nameof(Kilobytes));

    /// <summary>Gets the text Megabytes.</summary>
    public static string Megabytes => Get(nameof(Megabytes));

    /// <summary>Gets the text Gigabytes.</summary>
    public static string Gigabytes => Get(nameof(Gigabytes));

    /// <summary>Gets the text PerSecond.</summary>
    public static string PerSecond => Get(nameof(PerSecond));

    /// <summary>Gets the text Seconds.</summary>
    public static string Seconds => Get(nameof(Seconds));

    /// <summary>Gets the text Minutes.</summary>
    public static string Minutes => Get(nameof(Minutes));

    /// <summary>Gets the text HoursMinutes.</summary>
    public static string HoursMinutes => Get(nameof(HoursMinutes));

    /// <summary>Gets the text LauncherUpdateRejected.</summary>
    public static string LauncherUpdateRejected => Get(nameof(LauncherUpdateRejected));

    /// <summary>Gets the text LauncherUpdateFailed.</summary>
    public static string LauncherUpdateFailed => Get(nameof(LauncherUpdateFailed));

    /// <summary>Gets the text LauncherUpdateNotInstalled.</summary>
    public static string LauncherUpdateNotInstalled => Get(nameof(LauncherUpdateNotInstalled));

    /// <summary>Gets the text LauncherUpdateNotPublished.</summary>
    public static string LauncherUpdateNotPublished => Get(nameof(LauncherUpdateNotPublished));

    /// <summary>Gets the text UninstallTitle.</summary>
    public static string UninstallTitle => Get(nameof(UninstallTitle));

    /// <summary>Gets the text UninstallQuestion.</summary>
    public static string UninstallQuestion => Get(nameof(UninstallQuestion));

    private static string Get(string key) => ResourceManager.GetString(key, CultureInfo.CurrentUICulture) ?? key;
}
