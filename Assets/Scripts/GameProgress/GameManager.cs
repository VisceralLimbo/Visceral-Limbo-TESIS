using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("Progression")]
    public int currentLevel = 1;

    [Header("Inventory Persistence")]
    public List<SavedItem> savedInventory = new List<SavedItem>();

    [Header("Gulag Local System")]
    public Vector3 posAntesDeMorir;
    public bool AlreadyUseGulag = false; // chequeo si ya uso la chance

    [System.Serializable]
    public class SavedItem
    {
        public ItemDefinitionSO definition;
        public int stacks;
    }

    private void Update()
    {
        //BORRAR CUANDO QUERAMOS DEJAR DE TENER TPS

        if (Input.GetKeyDown(KeyCode.F8))
        {
            AdvanceLevelForTesting();
        }
    }
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    // cuando muere llamo a esto para guardar la pos
    public void DeathPosition(Vector3 posicion)
    {
        posAntesDeMorir = posicion;
        AlreadyUseGulag = true; // se uso el gulag
    }

    public void AdvanceLevel()
    {
        currentLevel++;
        AlreadyUseGulag = false; // para q no tenga otra chance de gulag al avanzar de nivel
    }

    public void GoToNexus() => StartCoroutine(WaitAndLoad("Nexus"));

    private IEnumerator WaitAndLoad(string sceneName)
    {
        yield return null;
        SceneManager.LoadScene(sceneName);
    }

    public void SavePlayerInventory(Dictionary<ItemDefinitionSO, ItemLogic> currentInventory)
    {
        savedInventory.Clear();
        foreach (var pair in currentInventory)
        {
            if (pair.Key != null && pair.Value != null)
            {
                savedInventory.Add(new SavedItem { definition = pair.Key, stacks = pair.Value.ItemStacks });
            }
        }
    }

    public bool AddItemToSavedInventory(ItemDefinitionSO definition, int stacks = 1)
    {
        if (definition == null || stacks <= 0)
        {
            Debug.LogWarning("no se guardo lo comprado");
            return false;
        }

        // chequeo si lo tengo guardado
        SavedItem existingItem = savedInventory.Find(
            x => x.definition == definition
        );

        if (existingItem != null)
        {
            // si existe le sumo el stack
            existingItem.stacks += stacks;
        }
        else
        {
            // si no creo nueva entry
            savedInventory.Add(new SavedItem
            {
                definition = definition,
                stacks = stacks
            });
        }

        Debug.Log($"COMPRE: {definition.ItemName} | STACKS: {stacks}");

        return true;
    }

    private void AdvanceLevelForTesting()
    {
        // solo funciona cuando estoy en el nivel (no en el nexus o menu)
        if (SceneManager.GetActiveScene().name != "Proc Gen Scene")
            return;

        // guardo el inv
        InventoryManager inventory = FindObjectOfType<InventoryManager>();

        if (inventory != null)
        {
            SavePlayerInventory(inventory.GetInventoryItems());
        }

        // paso lvl
        currentLevel++;

        // reinicio gulag
        AlreadyUseGulag = false;
        posAntesDeMorir = Vector3.zero;

        // no haya pausa
        Time.timeScale = 1f;

        Debug.Log($"ESTAS EN EL NIVEL {currentLevel}");

        // regenero proc gen en el siguiente lvl
        SceneManager.LoadScene("Proc Gen Scene");
    }
    public void ResetProgress()
    {
        // reinicio el lvl
        currentLevel = 1;

        // borro el inv
        savedInventory.Clear();

        // reset gulag
        AlreadyUseGulag = false;
        posAntesDeMorir = Vector3.zero;

        Debug.Log("reset a lvl 1");
    }

}