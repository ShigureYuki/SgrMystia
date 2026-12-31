using System.CommandLine;
using UnityEngine;

using SgrMystia.UI;

namespace SgrMystia.ConsoleSystem.Commands;

public static class LinkCommands
{
    private const string SgrMystiaUrl = "https://github.com/ShigureYuki/SgrMystia";
    private const string IzakayaUrl = "https://izakaya.cc/";

    public static void Register(RootCommand root)
    {
        var linkCmd = new Command("link", TextId.CmdDescLink.Get());

        var sgrMystiaCmd = new Command("SgrMystia", TextId.LinkDescSgrMystia.Get());
        sgrMystiaCmd.SetHandler(ctx =>
        {
            OpenUrl(SgrMystiaUrl);
            ctx.Log($"{ConsoleFormat.Ok(TextId.LinkDescSgrMystia.Get())} {ConsoleFormat.Dim(SgrMystiaUrl)}");
        });
        linkCmd.AddCommand(sgrMystiaCmd);

        var izakayaCmd = new Command("Izakaya", TextId.LinkDescIzakaya.Get());
        izakayaCmd.SetHandler(ctx =>
        {
            OpenUrl(IzakayaUrl);
            ctx.Log($"{ConsoleFormat.Ok(TextId.LinkDescIzakaya.Get())} {ConsoleFormat.Dim(IzakayaUrl)}");
        });
        linkCmd.AddCommand(izakayaCmd);

        // Default: show SgrMystia link
        linkCmd.SetHandler(ctx =>
        {
            OpenUrl(SgrMystiaUrl);
            ctx.Log($"{ConsoleFormat.Ok(TextId.LinkDescSgrMystia.Get())} {ConsoleFormat.Dim(SgrMystiaUrl)}");
        });

        root.AddCommand(linkCmd);
    }

    private static void OpenUrl(string url)
    {
        Application.OpenURL(url);
    }
}
