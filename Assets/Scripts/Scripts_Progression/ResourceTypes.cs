
using System;
using UnityEngine;

public enum ResourceType
{
    Gold,
    Wood,
    Stone,
    Iron,
    LichGem
}

[Serializable]
public class ResourceCost
{
    public ResourceType resource;

    [Min(0)]
    public int amount;
}
