using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class SaveData
{
    public int day;

    public Vector2 playerPosition;
    public int playerHealth;

    public List<Vector2> sheepPositions = new List<Vector2>();
    public int zombieSheep;
}