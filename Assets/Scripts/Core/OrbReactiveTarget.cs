using UnityEngine;

public class OrbReactiveTarget : MonoBehaviour
{
    private OrbFieldController owner;
    private int orbIndex = -1;

    public void Configure(OrbFieldController controller, int index)
    {
        owner = controller;
        orbIndex = index;
    }

    public void TryCut(Vector3 hitPoint, Vector3 hitNormal, Color cutColor)
    {
        if (owner == null)
        {
            return;
        }

        owner.TryCutOrb(orbIndex, hitPoint, hitNormal, cutColor);
    }
}

