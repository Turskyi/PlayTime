using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum Language { English, Ukrainian }

public class LocalizationManager : MonoBehaviour
{
    public static LocalizationManager Instance { get; private set; }

    public Language currentLanguage = Language.English;

    private Dictionary<string, string> enDict = new Dictionary<string, string>();
    private Dictionary<string, string> ukDict = new Dictionary<string, string>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        // Auto-detect system language
        if (Application.systemLanguage == SystemLanguage.Ukrainian)
        {
            currentLanguage = Language.Ukrainian;
        }

        InitDictionaries();
    }

    private void InitDictionaries()
    {
        // English
        enDict["GAME_TITLE"] = "PLAY TIME";
        enDict["HERO_NAME"] = "Dim";
        enDict["SCORE"] = "SCORE";
        enDict["GEMS"] = "GEMS";
        enDict["LIVES"] = "LIVES";
        enDict["TIME"] = "TIME";
        enDict["WORLD"] = "WORLD";
        enDict["HEALTH"] = "HEALTH";
        enDict["MATHEMATICAL"] = "MATHEMATICAL!";
        enDict["ALGEBRAIC"] = "ALGEBRAIC!";
        enDict["RHOMBUS"] = "RHOMBUS!";
        enDict["VICTORY"] = "VICTORY!";
        enDict["CHECKPOINT"] = "CHECKPOINT!";
        enDict["HEART_PLUS"] = "+1 HEART!";
        enDict["GRASSLANDS"] = "Grasslands";
        enDict["FROST_PEAKS"] = "Frost Peaks";
        enDict["DUNGEON_FORTRESS"] = "Dungeon Fortress";
        enDict["START_GAME"] = "START GAME";
        enDict["QUIT"] = "QUIT";
        enDict["GAME_OVER"] = "GAME OVER";

        // Ukrainian (Українська локалізація)
        ukDict["GAME_TITLE"] = "ЧАС ГРАТИ";
        ukDict["HERO_NAME"] = "Дім";
        ukDict["SCORE"] = "РАХУНОК";
        ukDict["GEMS"] = "КРИСТАЛИ";
        ukDict["LIVES"] = "ЖИТТЯ";
        ukDict["TIME"] = "ЧАС";
        ukDict["WORLD"] = "СВІТ";
        ukDict["HEALTH"] = "ЗДОРОВ'Я";
        ukDict["MATHEMATICAL"] = "МАТЕМАТИЧНО!";
        ukDict["ALGEBRAIC"] = "АЛГЕБРАЇЧНО!";
        ukDict["RHOMBUS"] = "РОМБІЧНО!";
        ukDict["VICTORY"] = "ПЕРЕМОГА!";
        ukDict["CHECKPOINT"] = "ТОЧКА ЗБЕРЕЖЕННЯ!";
        ukDict["HEART_PLUS"] = "+1 СЕРЦЕ!";
        ukDict["GRASSLANDS"] = "Зелені Землі";
        ukDict["FROST_PEAKS"] = "Крижані Піки";
        ukDict["DUNGEON_FORTRESS"] = "Підземелля";
        ukDict["START_GAME"] = "ПОЧАТИ ГРУ";
        ukDict["QUIT"] = "ВИЙТИ";
        ukDict["GAME_OVER"] = "ГРА ЗАКІНЧЕНА";
    }

    public string GetText(string key)
    {
        if (currentLanguage == Language.Ukrainian && ukDict.ContainsKey(key))
        {
            return ukDict[key];
        }
        if (enDict.ContainsKey(key))
        {
            return enDict[key];
        }
        return key;
    }

    public void ToggleLanguage()
    {
        currentLanguage = (currentLanguage == Language.English) ? Language.Ukrainian : Language.English;
    }
}
