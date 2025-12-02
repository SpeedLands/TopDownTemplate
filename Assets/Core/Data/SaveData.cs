using System;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class SaveData
{
    public Vector3 playerPosition;
    public string mabBoundary;
    public List<InventorySaveData> inventorySaveData;
    public List<InventorySaveData> hotBarSaveData;
    public List<ChestSaveData> chestSaveData;
    public List<QuestProgress> questProgressSaveData;
    public List<string> handinQuestIDs;
    public List<string> visitedMapAreas; 
    public List<string> collectedItems;
    public List<string> solvedPuzzles; // --- NUEVO ---
    public PlayerStatsSaveData playerStats;
}

[System.Serializable]
public class ChestSaveData
{
    public string chestID;
    public bool isOpened;
}

[System.Serializable]
public class PlayerStatsSaveData
{
    public int level;
    public int programmingSkill;
    public int maxHealth;
    public int baseDamage;
    public int currentExperience;
    public int experienceForNextLevel;
}