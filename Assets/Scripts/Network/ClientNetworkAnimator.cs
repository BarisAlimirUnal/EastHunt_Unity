using Unity.Netcode.Components;
using UnityEngine;

public class ClientNetworkAnimator : NetworkAnimator
{
    // Override this method to return false.
    // This tells Netcode: "The owner of this object decides the animation state, not just the Server."
    protected override bool OnIsServerAuthoritative()
    {
        return false;
    }
}