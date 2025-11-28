using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

public class BattleManager : MonoBehaviour
{
    public static BattleManager Instance;

    [Header("Referencias Principales")]
    [SerializeField] private BattleUIManager uiManager;
    [SerializeField] private PlayerHealth player;
    private PlayerStats playerStats;
    [SerializeField] private InventoryController inventory;

    [Header("Configuración de Batalla")]
    [SerializeField] private List<Comand> playerKnownCommands;
    // [SerializeField] private int maxErrors = 3;
    [SerializeField] private float playerTurnDuration = 15f;
    [Tooltip("Si acumulas esta cantidad de comandos rotos, pierdes.")]
    [SerializeField] private int maxBrokenCommandsAllowed = 3;

    [Header("Configuración de Audio")] // --- AUDIO: Nuevas variables ---
    [Tooltip("Música que sonará durante esta batalla")]
    [SerializeField] private AudioClip battleMusic;
    [Tooltip("Sonido de victoria (Jingle corto)")]
    [SerializeField] private AudioClip victoryStinger;
    [Tooltip("Sonido de derrota")]
    [SerializeField] private AudioClip defeatStinger;

    // --- Estado Interno ---
    private Coroutine playerTurnTimerCoroutine;
    private Enemy currentEnemy;
    private EnemyStats currentEnemyStats;
    private PlayerBattleStats battlePlayerStats;
    private List<Comand> usedCommandsThisTurn;
    private int errorCount;

    public enum BattleState { Inactive, PlayerTurn, Processing, EnemyTurn, Won, Lost }
    private BattleState state;
    private int activeBuffDamage = 0;      // Cuanto daño extra haces
    private int buffRemainingTurns = 0;    // Cuantos turnos quedan
    private Comand currentBuffCommand;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        if (player != null) playerStats = player.GetComponent<PlayerStats>();
        else Debug.LogError("Player reference is not set in BattleManager!");
    }

    public void StartBattle(Enemy enemy)
    {
        if (state != BattleState.Inactive) return;

        Debug.Log("Iniciando batalla contra: " + enemy.name);

        PauseController.SetPause(true); 

        this.currentEnemy = enemy;
        this.currentEnemyStats = enemy.GetComponent<EnemyStats>();

        if (currentEnemyStats == null) return;

        Debug.Log("Enemy Stats - Health: " + currentEnemyStats.currentHealth + "/" + currentEnemyStats.maxHealth);

        // --- AUDIO: Cambiar a música de batalla ---
        // Si el enemigo tiene música específica, úsala; si no, usa la default
        // Asumimos que EnemyStats podría tener un campo 'customMusic', si no, usa battleMusic
        if (battleMusic != null)
        {
            MusicManager.EnterCombat(battleMusic);
        }

        uiManager.ShowBattleUI(true);
        
        // player.GetComponent<PlayerMovement>().enabled = false;

        enemy.GetComponent<Collider2D>().enabled = false;
        enemy.GetComponent<Rigidbody2D>().simulated = false;
        enemy.GetComponent<SpriteRenderer>().enabled = false;

        errorCount = 0;
        usedCommandsThisTurn = new List<Comand>();
        // uiManager.UpdateErrorCount(errorCount);

        ApplyDiceBonuses();

        foreach (var comand in playerKnownCommands) comand.Reset();

        state = BattleState.PlayerTurn;
        uiManager.UpdateCommandStatusUI(playerKnownCommands, currentBuffCommand, buffRemainingTurns);
        uiManager.UpdateEnemyHealthBar(currentEnemyStats.currentHealth, currentEnemyStats.maxHealth);
        uiManager.LogToConsole("¡Un " + enemy.name + " te desafía! Escribe tus comandos.");
        uiManager.ShowConsole(false);
        uiManager.UpdatePlayerInfo("CHUY", playerStats.level);
    }

    public void ProcessPlayerCommands(string rawInput)
    {
        if (state != BattleState.PlayerTurn) return;

        if (playerTurnTimerCoroutine != null)
        {
            StopCoroutine(playerTurnTimerCoroutine);
            playerTurnTimerCoroutine = null;
        }

        uiManager.ShowConsole(true);
        state = BattleState.Processing;
        usedCommandsThisTurn.Clear();
        uiManager.LogToConsole("Procesando...");

        StartCoroutine(ProcessCommandsRoutine(rawInput));
    }

    private IEnumerator ProcessCommandsRoutine(string rawInput)
    {
        yield return new WaitForSeconds(1.5f);

        if (rawInput.ToLower().Contains("reparar") && rawInput.Split(',').Length > 1 && battlePlayerStats.level < 5)
        {
            HandleCommandError("Error: El comando 'reparar' debe usarse solo.");
            StartCoroutine(EndPlayerTurn());
            yield break;
        }

        string[] commandInputs = rawInput.Split(',').Select(cmd => cmd.Trim().ToLower()).ToArray();

        if (commandInputs.Length > 3)
        {
            HandleCommandError("Error: Máximo 3 comandos por turno.");
            StartCoroutine(EndPlayerTurn());
            yield break;
        }

        foreach (string input in commandInputs)
        {
            if (input.StartsWith("reparar(") && input.EndsWith(")"))
            {
                string commandToRepairName = input.Substring(8, input.Length - 9).Trim();
                Comand commandToRepair = playerKnownCommands.Find(c => c.comandKeyword.ToLower() == commandToRepairName);

                if (commandToRepair != null)
                {
                    if (commandToRepair.isBroken)
                    {
                        commandToRepair.isBroken = false;
                        uiManager.LogToConsole($"¡Éxito! '{commandToRepairName}' reparado.");
                        SoundEffectManager.Play("Repair"); // --- AUDIO: Sonido de reparación ---
                        uiManager.UpdateCommandStatusUI(playerKnownCommands, currentBuffCommand, buffRemainingTurns); 
                    }
                    else
                    {
                        uiManager.LogToConsole($"'{commandToRepairName}' no estaba roto.");
                    }
                }
                else
                {
                    HandleCommandError($"Error: No existe '{commandToRepairName}'.");
                }
                usedCommandsThisTurn.Add(playerKnownCommands.Find(c => c.comandKeyword == "reparar"));
            }
            else
            {
                Comand commandToExecute = playerKnownCommands.Find(c => c.comandKeyword.ToLower() == input);

                if (commandToExecute == null)
                {
                    HandleCommandError($"Error: Comando '{input}' no reconocido.");
                }
                else if (usedCommandsThisTurn.Contains(commandToExecute))
                {
                    HandleCommandError($"Error: Comando '{input}' ya usado.");
                }
                else if (commandToExecute.isBroken)
                {
                    HandleCommandError($"Error: Comando '{input}' está roto.");
                }
                else
                {
                    if (Random.value < battlePlayerStats.GetCommandFailureChance())
                    {
                        commandToExecute.isBroken = true;
                        // --- AUDIO: Sonido de rotura o fallo crítico ---
                        SoundEffectManager.Play("Break"); 
                        // HandleCommandError($"¡Oh no! '{input}' se ha roto.");
                        uiManager.LogToConsole($"¡Crack! '{input}' se ha roto."); 
                        uiManager.UpdateCommandStatusUI(playerKnownCommands, currentBuffCommand, buffRemainingTurns);
                        if (CheckIfTooManyBrokenCommands())
                        {
                            yield break; // Salimos de la rutina inmediatamente
                        }
                    }
                    else
                    {
                        uiManager.LogToConsole($"Ejecutando: {commandToExecute.description}");
                        ExecuteCommandEffect(commandToExecute);
                    }
                    usedCommandsThisTurn.Add(commandToExecute);
                }
            }
            yield return new WaitForSeconds(3.0f);
        }

        StartCoroutine(EndPlayerTurn());
    }

    private void ExecuteCommandEffect(Comand command)
    {
        switch (command.comandKeyword.ToLower())
        {
            case "atacar":
                int totalDamage = battlePlayerStats.baseDamage + command.power + activeBuffDamage;
                uiManager.TriggerEnemyAnimation("Damage");
                currentEnemyStats.TakeDamage(totalDamage);
                uiManager.UpdateEnemyHealthBar(currentEnemyStats.currentHealth, currentEnemyStats.maxHealth);
                
                // --- AUDIO: Sonido de ataque (con variación de pitch) ---
                SoundEffectManager.Play("Attack", true); 
                break;

            case "curar":
                player.Heal(command.power);
                
                // --- AUDIO: Sonido de curación mágica ---
                SoundEffectManager.Play("Heal");
                break;

            case "potenciar": // O el nombre que le pongas en el ScriptableObject
                activeBuffDamage = command.power;          // Guardamos el poder (ej. +5 daño)
                buffRemainingTurns = command.effectDuration; // Guardamos la duración (ej. 3 turnos)
                currentBuffCommand = command;              // Recordamos quién dio el buff
                
                uiManager.LogToConsole($"¡Poder aumentado en {command.power} por {command.effectDuration} turnos!");
                SoundEffectManager.Play("Charge"); // ¡Asegúrate de tener este sonido!

                // Actualizamos la UI para que aparezca el numerito
                uiManager.UpdateCommandStatusUI(playerKnownCommands, currentBuffCommand, buffRemainingTurns);
                break;

            case "try-catch": 
                
                // 1. CALCULAR DAÑO MASIVO
                // Sumamos daño base + poder del comando + buff activo
                int baseCalc = battlePlayerStats.baseDamage + command.power + activeBuffDamage;
                
                // OPCIONAL: ¡Multiplicador Crítico! (Por ser difícil, hace daño x1.5)
                int ultimateDamage = Mathf.FloorToInt(baseCalc * 1.5f);

                uiManager.LogToConsole($"¡ATAQUE DEFINITIVO! Daño masivo: {ultimateDamage}");

                // 2. ACTUALIZAR UI DEL ENEMIGO
                
                
                // 3. ANIMACIÓN Y EFECTOS
                // Podrías tener una animación especial llamada "Ultimate" o "HeavyHit"
                uiManager.TriggerEnemyAnimation("Damage"); 
                
                // 4. APLICAR DAÑO
                currentEnemyStats.TakeDamage(ultimateDamage);
                
                uiManager.UpdateEnemyHealthBar(currentEnemyStats.currentHealth, currentEnemyStats.maxHealth);

                // 5. SONIDO ÉPICO
                // Asegúrate de agregar un sonido fuerte como "Thunder" o "SwordSlashHeavy"
                SoundEffectManager.Play("Attack", true); 
                break;

            case "reparar":
                break;
        }
    }

    private void HandleCommandError(string message)
    {
        errorCount++;
        // uiManager.UpdateErrorCount(errorCount);
        uiManager.LogToConsole(message);
        
        // --- AUDIO: Sonido de error/buzzer ---
        SoundEffectManager.Play("Error");

        // if (errorCount >= maxErrors)
        // {
        //     state = BattleState.Lost;
        // }
    }

    private IEnumerator EndPlayerTurn()
    {
        uiManager.LogToConsole("Fin del turno del jugador.");
        yield return new WaitForSeconds(3.0f);

        if (buffRemainingTurns > 0)
        {
            buffRemainingTurns--; // Restamos 1 turno
            
            if (buffRemainingTurns <= 0)
            {
                // Se acabó el efecto
                activeBuffDamage = 0;
                currentBuffCommand = null;
                uiManager.LogToConsole("El efecto de potenciación se ha desvanecido.");
            }
            
            // Actualizamos la UI (para bajar el número o quitarlo)
            uiManager.UpdateCommandStatusUI(playerKnownCommands, currentBuffCommand, buffRemainingTurns);
        }

        yield return new WaitForSecondsRealtime(3.0f);

        if (state == BattleState.Lost)
        {
            EndBattle(false);
        }
        else if (currentEnemyStats.IsDead())
        {
            state = BattleState.Won;
            EndBattle(true);
        }
        else
        {
            StartCoroutine(EnemyTurn());
        }
    }

    private IEnumerator EnemyTurn()
    {
        state = BattleState.EnemyTurn;
        uiManager.ShowConsole(true);
        uiManager.LogToConsole("Turno del enemigo...");
        yield return new WaitForSeconds(1.5f);

        if (currentEnemyStats.isChargingSpecial)
        {
            uiManager.LogToConsole($"¡{currentEnemy.name} desata su ataque!");
            uiManager.TriggerEnemyAnimation("Attack");
            
            // --- AUDIO: Sonido de ataque especial enemigo ---
            // SoundEffectManager.Play("EnemyAttackSpecial", true);
            
            player.TakeDamage(currentEnemyStats.chargedAction.power);
            currentEnemyStats.isChargingSpecial = false;
        }
        else
        {
            EnemyAction action = ChooseEnemyAction();
            if (action != null)
            {
                switch (action.type)
                {
                    case EnemyAction.ActionType.Attack:
                        uiManager.LogToConsole($"¡{currentEnemy.name} ataca!");
                        uiManager.TriggerEnemyAnimation("Attack");
                        
                        // --- AUDIO: Sonido de golpe del enemigo ---
                        SoundEffectManager.Play("EnemyAttack", true);
                        
                        player.TakeDamage(action.power);
                        break;
                    case EnemyAction.ActionType.Heal:
                        uiManager.LogToConsole($"¡{currentEnemy.name} se cura!");
                        
                        // --- AUDIO: Sonido de curación enemigo ---
                        SoundEffectManager.Play("EnemyHeal");
                        
                        currentEnemyStats.Heal(action.power);
                        uiManager.UpdateEnemyHealthBar(currentEnemyStats.currentHealth, currentEnemyStats.maxHealth);
                        break;
                    case EnemyAction.ActionType.SpecialAttack:
                        uiManager.LogToConsole($"¡{currentEnemy.name} carga energía!");
                        
                        // --- AUDIO: Sonido de carga de energía ---
                        SoundEffectManager.Play("Charge");
                        
                        currentEnemyStats.isChargingSpecial = true;
                        currentEnemyStats.chargedAction = action;
                        break;
                }
            }
        }

        yield return new WaitForSeconds(1.5f);

        if (player.currentHealth <= 0)
        {
            state = BattleState.Lost;
            EndBattle(false);
        }
        else
        {
            StartCoroutine(StartPlayerTurn());
        }
    }

    // ... (ChooseEnemyAction se mantiene igual) ...
    private EnemyAction ChooseEnemyAction()
    {
        if (currentEnemyStats.actions == null || currentEnemyStats.actions.Count == 0) return null;
        float totalChance = currentEnemyStats.actions.Sum(a => a.chance);
        float randomPoint = Random.value * totalChance;
        foreach (var action in currentEnemyStats.actions) {
            if (randomPoint < action.chance) return action;
            randomPoint -= action.chance;
        }
        return currentEnemyStats.actions[0];
    }

    private IEnumerator StartPlayerTurn()
    {
        state = BattleState.PlayerTurn;
        uiManager.LogToConsole("Tu turno. Escribe tus comandos.");
        uiManager.ShowConsole(false);

        playerTurnTimerCoroutine = StartCoroutine(PlayerTurnTimerRoutine());
        yield return null;
    }

    private IEnumerator PlayerTurnTimerRoutine()
    {
        float timer = playerTurnDuration;
        while (timer > 0)
        {
            timer -= Time.deltaTime;
            uiManager.UpdateTimer(timer / playerTurnDuration);
            yield return null;
        }

        uiManager.LogToConsole("¡Tiempo agotado!");
        uiManager.ShowConsole(true);
        
        // --- AUDIO: Sonido de tiempo agotado ---
        SoundEffectManager.Play("Timeout");
        
        yield return new WaitForSeconds(1.5f);
        StartCoroutine(EndPlayerTurn());
    }

    // ... (ApplyDiceBonuses se mantiene igual) ...
    private void ApplyDiceBonuses()
    {
        battlePlayerStats = new PlayerBattleStats(playerStats);
        if (inventory != null) {
            foreach (Transform slotTransform in inventory.inventoryPanel.transform) {
                Slot slot = slotTransform.GetComponent<Slot>();
                if (slot != null && slot.currentItem != null) {
                    Item item = slot.currentItem.GetComponent<Item>();
                    if (item != null && item.diceData != null) {
                        battlePlayerStats.baseDamage += item.diceData.damageBonus;
                        battlePlayerStats.maxHealth += item.diceData.maxHealthBonus;
                        battlePlayerStats.failureChanceReduction += item.diceData.failureChanceReduction;
                    }
                }
            }
        }
        player.GetComponent<PlayerHealth>().UpdateMaxHealthInBattle(battlePlayerStats.maxHealth);
    }

    private void EndBattle(bool playerWon)
    {
        if (playerWon)
        {
            uiManager.LogToConsole("¡VICTORIA!");
            
            // --- AUDIO: Música o Jingle de Victoria ---
            // if (victoryStinger != null) SoundEffectManager.PlayVoice(victoryStinger); // Usamos Voice o Music, o SFX normal
            // else SoundEffectManager.Play("Win");

            int xpGained = currentEnemyStats.experienceValue;
            playerStats.AddExperience(xpGained);
            uiManager.LogToConsole($"¡Ganaste {xpGained} XP!");
            Destroy(currentEnemy.gameObject);
        }
        else
        {
            uiManager.LogToConsole("DERROTA...");
            
            // --- AUDIO: Música o Jingle de Derrota ---
            // if (defeatStinger != null) SoundEffectManager.PlayVoice(defeatStinger);
            // else SoundEffectManager.Play("Lose");

            currentEnemy.GetComponent<Collider2D>().enabled = true;
            currentEnemy.GetComponent<Rigidbody2D>().simulated = true;
            currentEnemy.GetComponent<SpriteRenderer>().enabled = true;
        }

        StartCoroutine(ReturnToWorld());
    }

    private IEnumerator ReturnToWorld()
    {
        yield return new WaitForSeconds(3f); 
        
        // --- AUDIO: Importante - Volver a la música del mundo ---
        MusicManager.ExitCombat();

        uiManager.ShowBattleUI(false);
        player.GetComponent<PlayerMovement>().enabled = true;
        state = BattleState.Inactive;
        PauseController.SetPause(false);
    }

    // Función auxiliar para contar cuántos iconos hay en la caja de error
    private bool CheckIfTooManyBrokenCommands()
    {
        int brokenCount = 0;
        foreach (var cmd in playerKnownCommands)
        {
            if (cmd.isBroken) brokenCount++;
        }

        // Si tenemos más o igual que el límite (ej. 3), perdemos
        if (brokenCount >= maxBrokenCommandsAllowed)
        {
            state = BattleState.Lost;
            uiManager.LogToConsole("¡SISTEMA CRÍTICO! Demasiados comandos rotos.");
            EndBattle(false);
            return true; // Retorna verdadero: Hemos perdido
        }
        return false; // Seguimos vivos
    }
}