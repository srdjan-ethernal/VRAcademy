using System;
using UnityEngine;

internal enum PpeRoom { Foundry, Precision, Fieldworks }

internal static class PpeRooms
{
    internal static readonly PpeRoom[] All = { PpeRoom.Foundry, PpeRoom.Precision, PpeRoom.Fieldworks };

    internal static PpeRoom OnLoad(string url)
    {
        if (Uri.TryCreate(url, UriKind.Absolute, out var address))
            foreach (var pair in address.Query.TrimStart('?').Split('&'))
            {
                var field = pair.Split('=');
                if (field.Length != 2 || !field[0].Equals("Room", StringComparison.OrdinalIgnoreCase)) continue;
                foreach (var room in All)
                    if (field[1].Equals(room.ToString(), StringComparison.OrdinalIgnoreCase)) return room;
            }
        return All[UnityEngine.Random.Range(0, All.Length)];
    }

    internal static string Label(this PpeRoom room, bool sr) => room switch
    {
        PpeRoom.Foundry => sr ? "Industrijska radionica" : "Industrial workshop",
        PpeRoom.Precision => sr ? "Laboratorija" : "Materials laboratory",
        _ => sr ? "Servisni depo" : "Field service depot"
    };

    internal static Color32 Tint(this PpeRoom room, Color32 foundry, Color32 precision, Color32 fieldworks) =>
        room == PpeRoom.Foundry ? foundry : room == PpeRoom.Precision ? precision : fieldworks;
}
