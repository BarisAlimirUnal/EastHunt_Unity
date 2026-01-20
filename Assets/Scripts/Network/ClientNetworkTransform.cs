using Unity.Netcode.Components;
using UnityEngine;

public class ClientNetworkTransform : NetworkTransform
{
    // Allows the Client (Owner) to tell the Server where they are.
    protected override bool OnIsServerAuthoritative()
    {
        return false;
    }
}