using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LyrHifi.Ui.Models.Json;

/// <summary>
/// The JSON of the API: <c>snake_case</c>, unknown members and duplicate members rejected, every member without a
/// default required.
/// </summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    RespectNullableAnnotations = true,
    RespectRequiredConstructorParameters = true,
    AllowOutOfOrderMetadataProperties = true,
    AllowDuplicateProperties = false,
    Converters = [typeof(SocketAddressConverter), typeof(SnakeCaseEnumConverter<VulkanProfile>), typeof(ShortestDoubleConverter)])]
[JsonSerializable(typeof(ErrorEnvelope))]
[JsonSerializable(typeof(HealthResponse))]
[JsonSerializable(typeof(LoginRequest))]
[JsonSerializable(typeof(AuthSession))]
[JsonSerializable(typeof(SetupState))]
[JsonSerializable(typeof(RuntimeSettings))]
[JsonSerializable(typeof(SettingsUpdate))]
[JsonSerializable(typeof(SourceCheckRequest))]
[JsonSerializable(typeof(SourceCheck))]
[JsonSerializable(typeof(SystemInfo))]
[JsonSerializable(typeof(EngineCheck))]
[JsonSerializable(typeof(BridgeLogPage))]
[JsonSerializable(typeof(LogLevelView))]
[JsonSerializable(typeof(LogLevelChange))]
[JsonSerializable(typeof(List<RegisteredPlayer>))]
[JsonSerializable(typeof(List<PlayerStatus>))]
[JsonSerializable(typeof(AssignmentRequest))]
[JsonSerializable(typeof(ProfileAssignmentResponse))]
[JsonSerializable(typeof(PlayerLogPage))]
[JsonSerializable(typeof(PlayerLogLevelView))]
[JsonSerializable(typeof(PlayerLogLevelChange))]
[JsonSerializable(typeof(ConversionView))]
[JsonSerializable(typeof(PlayerConversion))]
[JsonSerializable(typeof(ConversionSection.Pcm), TypeInfoPropertyName = "ConversionSectionPcm")]
[JsonSerializable(typeof(ConversionSection.Dsd), TypeInfoPropertyName = "ConversionSectionDsd")]
[JsonSerializable(typeof(AudioFormat.Pcm), TypeInfoPropertyName = "AudioFormatPcm")]
[JsonSerializable(typeof(AudioFormat.Dsd), TypeInfoPropertyName = "AudioFormatDsd")]
[JsonSerializable(typeof(DeviceFormat.Pcm), TypeInfoPropertyName = "DeviceFormatPcm")]
[JsonSerializable(typeof(DeviceFormat.Dsd), TypeInfoPropertyName = "DeviceFormatDsd")]
[JsonSerializable(typeof(StepFormat.Pcm), TypeInfoPropertyName = "StepFormatPcm")]
[JsonSerializable(typeof(StepFormat.Dsd), TypeInfoPropertyName = "StepFormatDsd")]
[JsonSerializable(typeof(ConversionMode.Automatic), TypeInfoPropertyName = "ConversionModeAutomatic")]
[JsonSerializable(typeof(Depth.Automatic), TypeInfoPropertyName = "DepthAutomatic")]
[JsonSerializable(typeof(Depth.Fixed), TypeInfoPropertyName = "DepthFixed")]
[JsonSerializable(typeof(PcmRate.Source), TypeInfoPropertyName = "PcmRateSource")]
[JsonSerializable(typeof(PcmRate.DacMaximum), TypeInfoPropertyName = "PcmRateDacMaximum")]
[JsonSerializable(typeof(PcmRate.Fixed), TypeInfoPropertyName = "PcmRateFixed")]
[JsonSerializable(typeof(DsdRate.Source), TypeInfoPropertyName = "DsdRateSource")]
[JsonSerializable(typeof(DsdRate.DacMaximum), TypeInfoPropertyName = "DsdRateDacMaximum")]
[JsonSerializable(typeof(DsdRate.Fixed), TypeInfoPropertyName = "DsdRateFixed")]
[JsonSerializable(typeof(List<ProfileListing>))]
[JsonSerializable(typeof(AudioProfile))]
[JsonSerializable(typeof(ProfileDocument))]
[JsonSerializable(typeof(EqElement))]
[JsonSerializable(typeof(FirElement))]
[JsonSerializable(typeof(GainElement))]
[JsonSerializable(typeof(DelayElement))]
[JsonSerializable(typeof(CrossfeedElement))]
[JsonSerializable(typeof(FirfitElement))]
[JsonSerializable(typeof(BiquadElement))]
[JsonSerializable(typeof(ProfileUpdate))]
[JsonSerializable(typeof(ProfileImportPreview))]
[JsonSerializable(typeof(ProfileCatalog))]
[JsonSerializable(typeof(ResponseRequest))]
[JsonSerializable(typeof(ProfileResponse))]
[JsonSerializable(typeof(List<FirImpulse>))]
[JsonSerializable(typeof(FirImpulse))]
[JsonSerializable(typeof(ImpulseUpdate))]
[JsonSerializable(typeof(VariantResponse))]
[JsonSerializable(typeof(SampleRates))]
[JsonSerializable(typeof(ControlSnapshot))]
[JsonSerializable(typeof(LiveSnapshot))]
[JsonSerializable(typeof(ControlSettings.Lms), TypeInfoPropertyName = "ControlSettingsLms")]
[JsonSerializable(typeof(ControlSettings.Roon), TypeInfoPropertyName = "ControlSettingsRoon")]
[JsonSerializable(typeof(ControlUpdate.Lms), TypeInfoPropertyName = "ControlUpdateLms")]
[JsonSerializable(typeof(ControlUpdate.Roon), TypeInfoPropertyName = "ControlUpdateRoon")]
[JsonSerializable(typeof(ControlInfo))]
[JsonSerializable(typeof(List<PlayerEntry>))]
[JsonSerializable(typeof(List<RoonZoneChoice>))]
[JsonSerializable(typeof(RoonPairing))]
[JsonSerializable(typeof(RoonPairingRequest))]
[JsonSerializable(typeof(PlayerListLive))]
[JsonSerializable(typeof(PlayerLive))]
[JsonSerializable(typeof(PlayerSnapshot))]
[JsonSerializable(typeof(QueuePage))]
[JsonSerializable(typeof(PlayerCommand))]
[JsonSerializable(typeof(PlaylistEdit))]
[JsonSerializable(typeof(Page<Artist>), TypeInfoPropertyName = "PageArtist")]
[JsonSerializable(typeof(Page<Album>), TypeInfoPropertyName = "PageAlbum")]
[JsonSerializable(typeof(Page<Track>), TypeInfoPropertyName = "PageTrack")]
[JsonSerializable(typeof(Page<Genre>), TypeInfoPropertyName = "PageGenre")]
[JsonSerializable(typeof(Page<Playlist>), TypeInfoPropertyName = "PagePlaylist")]
[JsonSerializable(typeof(Page<CatalogItem>), TypeInfoPropertyName = "PageCatalogItem")]
[JsonSerializable(typeof(Page<Service>), TypeInfoPropertyName = "PageService")]
[JsonSerializable(typeof(CatalogDetail))]
[JsonSerializable(typeof(CatalogFolder))]
[JsonSerializable(typeof(ArtistDetail))]
[JsonSerializable(typeof(AlbumDetail))]
[JsonSerializable(typeof(GenreDetail))]
[JsonSerializable(typeof(PlaylistDetail))]
[JsonSerializable(typeof(ItemPlay))]
[JsonSerializable(typeof(ItemPlayResult))]
public sealed partial class ModelsJsonContext : JsonSerializerContext
{
    /// <summary>The context with the relaxed encoder: text outside ASCII is written as it is.</summary>
    public static ModelsJsonContext Relaxed =>
        field ??= new(new JsonSerializerOptions(Default.Options) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
}
