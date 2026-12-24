using System.Text;
using dnlib.DotNet;

namespace NekiAvatarPatch.Rendering;

public static class GameMemberList
{
    private const string ResourceName = "NekiPlus.members.txt";

    public static void Embed(
        ModuleDefMD module, RenderParts parts, ClientParts client,
        OptionsParts options, ResultsParts results, DialogParts dialogs, BoardParts board, TextButtonParts texts,
        LogoParts logo, NoticeParts notices, ProfileCardParts card)
    {
        IEnumerable<string> lines = Of(parts).Concat(Of(client)).Concat(Of(options)).Concat(Of(results))
            .Concat(Of(dialogs))
            .Concat(Of(board))
            .Concat(Of(texts))
            .Concat(Of(logo))
            .Concat(Of(notices))
            .Concat(Of(card))
            .Select(member => $"{member.Key}={member.Value.MDToken.Raw:X8}");
        byte[] text = Encoding.UTF8.GetBytes(string.Join("\n", lines));
        module.Resources.Add(new EmbeddedResource(
            ResourceName, text, ManifestResourceAttributes.Private));
    }

    private static Dictionary<string, IMDTokenProvider> Of(RenderParts parts)
    {
        Dictionary<string, IMDTokenProvider> members = new Dictionary<string, IMDTokenProvider>
        {
            ["baseFramebuffer"] = parts.BaseFramebuffer,
            ["gameWindow"] = parts.GameWindow,
            ["mode"] = parts.Mode,
            ["screen"] = parts.Screen,
            ["player"] = parts.Player,
            ["playerScore"] = parts.PlayerScore,
            ["audioTime"] = parts.AudioTime,
            ["currentTrack"] = parts.CurrentTrack,
            ["expectsSpeakerDelay"] = parts.ExpectsSpeakerDelay,
            ["trackChannel"] = parts.TrackChannel,
            ["trackRate"] = parts.TrackRate,
            ["trackLength"] = parts.TrackLength,
            ["watchReplay"] = parts.WatchReplay,
            ["seekReplay"] = parts.SeekReplay,
            ["pauseReplay"] = parts.PauseReplay,
            ["judgements"] = parts.Judgements,
            ["dim"] = parts.Dim,
            ["countsPp"] = parts.PpCounter.FindMethod("get_IsSupported"),
            ["ppIsReady"] = parts.PpCounter.FindMethod("get_IsReady"),
        };
        string[] counts = { "hit300", "hit100", "hit50", "geki", "katu", "miss" };
        for (int index = 0; index < counts.Length; index++)
        {
            members[counts[index]] = parts.HitCounts[index];
        }
        return members;
    }

    private static Dictionary<string, IMDTokenProvider> Of(ClientParts client)
    {
        return new Dictionary<string, IMDTokenProvider>
        {
            ["settings"] = client.Settings,
            ["currentMap"] = client.CurrentMap,
            ["mapPath"] = client.MapPath,
            ["scoreReplay"] = client.ScoreReplay,
            ["scoreHasReplay"] = client.ScoreHasReplay,
            ["dialog"] = client.Dialog,
            ["dialogButton"] = client.DialogButton,
            ["openDialog"] = client.OpenDialog,
            ["colour"] = client.Colour,
            ["setMode"] = client.SetMode,
            ["dataFile"] = client.DataFile,
            ["cursorPlace"] = client.CursorPlace,
            ["profilePicture"] = client.ProfilePicture,
        };
    }

    private static Dictionary<string, IMDTokenProvider> Of(ResultsParts results)
    {
        return new Dictionary<string, IMDTokenProvider>
        {
            ["whenDownloaded"] = results.WhenDownloaded,
            ["download"] = results.Download,
            ["replayData"] = results.ReplayData,
            ["replayFrames"] = results.ReplayFrames,
            ["framesText"] = results.FramesText,
            ["compress"] = results.Compress,
            ["writeReplay"] = results.WriteReplay,
        };
    }

    private static Dictionary<string, IMDTokenProvider> Of(DialogParts dialogs)
    {
        return new Dictionary<string, IMDTokenProvider>
        {
            ["shownDialog"] = dialogs.Shown,
            ["dialogLayer"] = dialogs.Layer,
            ["layerSprites"] = dialogs.LayerSprites,
            ["layerHasArea"] = dialogs.LayerHasArea,
            ["layerCentres"] = dialogs.LayerCentres,
            ["spritePlace"] = dialogs.SpritePlace,
            ["spriteStart"] = dialogs.SpriteStart,
            ["spriteAnchor"] = dialogs.SpriteAnchor,
            ["spriteMoves"] = dialogs.SpriteMoves,
            ["textBox"] = dialogs.TextBox,
            ["textChanged"] = dialogs.TextChanged,
            ["moveKind"] = dialogs.MoveKind,
            ["moveFrom"] = dialogs.MoveFrom,
            ["moveTo"] = dialogs.MoveTo,
        };
    }

    private static Dictionary<string, IMDTokenProvider> Of(BoardParts board)
    {
        return new Dictionary<string, IMDTokenProvider>
        {
            ["mapScores"] = board.Scores,
            ["mapBest"] = board.Best,
            ["mapStatus"] = board.Status,
            ["mapOnlineId"] = board.OnlineId,
            ["scoreFromLine"] = board.ScoreFromLine,
            ["onlineScores"] = board.OnlineScores,
        };
    }

    private static Dictionary<string, IMDTokenProvider> Of(TextButtonParts texts)
    {
        return new Dictionary<string, IMDTokenProvider>
        {
            ["newText"] = texts.NewText,
            ["setText"] = texts.SetText,
            ["textInk"] = texts.SetInk,
            ["textFill"] = texts.SetFill,
            ["textEdge"] = texts.SetEdge,
            ["textCorners"] = texts.Corners,
            ["textAlignment"] = texts.Alignment,
            ["textPadding"] = texts.Padding,
            ["textClickable"] = texts.Clickable,
            ["clicksOnRelease"] = texts.ClicksOnRelease,
            ["whenEntered"] = texts.WhenEntered,
            ["whenLeft"] = texts.WhenLeft,
            ["whenClicked"] = texts.WhenClicked,
        };
    }

    private static Dictionary<string, IMDTokenProvider> Of(LogoParts logo)
    {
        return new Dictionary<string, IMDTokenProvider>
        {
            ["loadPicture"] = logo.LoadPicture,
            ["takePicture"] = logo.TakePicture,
            ["pictureWidth"] = logo.PictureWidth,
            ["pictureHeight"] = logo.PictureHeight,
        };
    }

    private static Dictionary<string, IMDTokenProvider> Of(NoticeParts notices)
    {
        return new Dictionary<string, IMDTokenProvider>
        {
            ["playerCard"] = notices.PlayerCard,
            ["cardSprites"] = notices.CardSprites,
            ["spriteBox"] = notices.SpriteBox,
            ["menuLayer"] = notices.MenuLayer,
            ["layerLight"] = notices.LayerLight,
            ["options"] = notices.Options,
            ["optionsAreOpen"] = notices.OptionsAreOpen,
            ["playSample"] = notices.PlaySample,
            ["isFullyOffline"] = notices.IsFullyOffline,
        };
    }

    private static Dictionary<string, IMDTokenProvider> Of(ProfileCardParts card)
    {
        Dictionary<string, IMDTokenProvider> members = new Dictionary<string, IMDTokenProvider>
        {
            ["openLocalProfile"] = card.OpenLocalProfile,
            ["isInMultiplayer"] = card.IsInMultiplayer,
        };
        for (int index = 0; index < card.Windows.Count; index++)
        {
            members[$"profileWindow{index}"] = card.Windows[index];
        }
        return members;
    }

    private static Dictionary<string, IMDTokenProvider> Of(OptionsParts options)
    {
        return new Dictionary<string, IMDTokenProvider>
        {
            ["addOption"] = options.AddItem,
            ["optionsTab"] = options.Tab,
            ["optionsTabTitle"] = options.TabTitle,
            ["optionsTextBox"] = options.TextBox,
            ["optionsItem"] = options.Item,
            ["optionsWords"] = options.Words,
            ["optionsSetSize"] = options.SetSize,
            ["optionsSprites"] = options.Sprites,
            ["addSprite"] = options.AddSprite,
            ["sprite"] = options.Sprite,
            ["spriteScale"] = options.SpriteScale,
            ["spriteStretch"] = options.SpriteStretch,
            ["spriteStays"] = options.SpriteStays,
            ["spriteBox"] = options.SpriteBox,
            ["pictureFrom"] = options.PictureFrom,
        };
    }
}
