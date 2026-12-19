using System.Collections.Generic;
using SanAndreasUnity.CustomContent;
using SanAndreasUnity.Net;
using UGameCore.Utilities;
using UnityEngine;

namespace SanAndreasUnity.Commands
{
    /// <summary>
    /// Lenh admin spawn xe/sung custom qua chat cua game:
    ///   /cveh [ten|so thu tu]   - spawn xe custom truoc nguoi choi va lai luon
    ///   /cvehlist               - liet ke cac xe custom
    ///   /cdveh                  - xoa cac xe custom da spawn
    ///   /cgun [ten|so thu tu]   - trang bi sung custom
    ///   /cgunlist               - liet ke cac sung custom
    /// Cac lenh spawn/equip chi chay voi quyen server (admin hoac nguoi choi chinh).
    /// Xe/sung custom hien la noi dung local (chua dong bo qua mang) - xem CUSTOM_CONTENT.md.
    /// </summary>
    public class CustomCommands : MonoBehaviour
    {
        public static CustomCommands Singleton { get; private set; }

        public const int MaxCustomVehiclesPerPlayer = 3;

        readonly Dictionary<Player, List<CustomVehicleController>> m_perPlayerVehicles =
            new Dictionary<Player, List<CustomVehicleController>>();

        int nextVehicleIndex;
        int nextWeaponIndex;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoCreate()
        {
            if (FindObjectOfType<CustomCommands>() == null)
            {
                var go = new GameObject("CustomCommands (dev)");
                go.AddComponent<CustomCommands>();
            }
        }

        void Awake()
        {
            Singleton = this;
        }

        void Start()
        {
            Player.onDisable += PlayerOnDisable;

            if (CommandManager.Singleton == null)
            {
                Debug.LogWarning("[CustomCommands] CommandManager khong co trong scene, khong dang ky duoc lenh.");
                return;
            }

            var commands = new CommandManager.CommandInfo[]
            {
                new CommandManager.CommandInfo("cveh", "spawn custom vehicle (admin)", false, false, 1f),
                new CommandManager.CommandInfo("cgun", "equip custom weapon (admin)", false, false, 0.5f),
                new CommandManager.CommandInfo("cdveh", "destroy my custom vehicles (admin)", false, false, 0f),
                new CommandManager.CommandInfo("cvehlist", "list custom vehicles", true, false, 0f),
                new CommandManager.CommandInfo("cgunlist", "list custom weapons", true, false, 0f),
            };

            foreach (var immutableCmd in commands)
            {
                var cmd = immutableCmd;
                cmd.commandHandler = ProcessCommand;
                CommandManager.Singleton.RegisterCommand(cmd);
            }
        }

        void OnDestroy()
        {
            Player.onDisable -= PlayerOnDisable;
            if (Singleton == this)
            {
                Singleton = null;
            }
        }

        void PlayerOnDisable(Player player)
        {
            m_perPlayerVehicles.Remove(player);
            if (CustomContentManager.Instance != null)
            {
                CustomContentManager.Instance.DespawnAllVehicles();
            }
        }

        CustomContentManager GetManager()
        {
            if (CustomContentManager.Instance != null)
            {
                return CustomContentManager.Instance;
            }
            return FindObjectOfType<CustomContentManager>();
        }

        bool TryResolveVehicle(string argument, out CustomVehicleDefinition definition, out string error)
        {
            definition = null;
            error = null;
            var manager = GetManager();
            if (manager == null || manager.vehicleDefinitions == null || manager.vehicleDefinitions.Count == 0)
            {
                error = "No custom vehicle definitions available";
                return false;
            }

            var list = manager.vehicleDefinitions;
            if (string.IsNullOrWhiteSpace(argument))
            {
                definition = list[nextVehicleIndex % list.Count];
                nextVehicleIndex++;
                return true;
            }

            if (int.TryParse(argument, out int index))
            {
                if (index < 0 || index >= list.Count)
                {
                    error = $"Vehicle index out of range (0..{list.Count - 1}). Use cvehlist";
                    return false;
                }
                definition = list[index];
                return true;
            }

            foreach (var def in list)
            {
                if (def != null && string.Equals(def.displayName, argument, System.StringComparison.OrdinalIgnoreCase))
                {
                    definition = def;
                    return true;
                }
            }

            error = $"Unknown custom vehicle '{argument}'. Use cvehlist";
            return false;
        }

        bool TryResolveWeapon(string argument, out CustomWeaponDefinition definition, out string error)
        {
            definition = null;
            error = null;
            var manager = GetManager();
            if (manager == null || manager.weaponDefinitions == null || manager.weaponDefinitions.Count == 0)
            {
                error = "No custom weapon definitions available";
                return false;
            }

            var list = manager.weaponDefinitions;
            if (string.IsNullOrWhiteSpace(argument))
            {
                definition = list[nextWeaponIndex % list.Count];
                nextWeaponIndex++;
                return true;
            }

            if (int.TryParse(argument, out int index))
            {
                if (index < 0 || index >= list.Count)
                {
                    error = $"Weapon index out of range (0..{list.Count - 1}). Use cgunlist";
                    return false;
                }
                definition = list[index];
                return true;
            }

            foreach (var def in list)
            {
                if (def != null && string.Equals(def.displayName, argument, System.StringComparison.OrdinalIgnoreCase))
                {
                    definition = def;
                    return true;
                }
            }

            error = $"Unknown custom weapon '{argument}'. Use cgunlist";
            return false;
        }

        CommandManager.ProcessCommandResult ProcessCommand(CommandManager.ProcessCommandContext context)
        {
            string[] arguments = CommandManager.SplitCommandIntoArguments(context.command);
            if (arguments.Length == 0)
            {
                return CommandManager.ProcessCommandResult.InvalidCommand;
            }

            string argument = arguments.Length > 1 ? CommandManager.GetRestOfTheCommand(context.command, 1) : "";

            switch (arguments[0])
            {
                case "cveh":
                {
                    var player = context.player;
                    Transform pedTransform = player != null && player.OwnedPed != null ? player.OwnedPed.transform : null;
                    if (player != null && pedTransform == null)
                    {
                        return CommandManager.ProcessCommandResult.Error("Your ped must be alive to spawn a custom vehicle");
                    }

                    if (!TryResolveVehicle(argument, out var definition, out string error))
                    {
                        return CommandManager.ProcessCommandResult.Error(error);
                    }

                    if (player != null)
                    {
                        if (!m_perPlayerVehicles.TryGetValue(player, out var mine))
                        {
                            mine = new List<CustomVehicleController>();
                            m_perPlayerVehicles[player] = mine;
                        }
                        mine.RemoveDeadObjects();
                        if (mine.Count >= MaxCustomVehiclesPerPlayer)
                        {
                            return CommandManager.ProcessCommandResult.Error($"You can have a maximum of {MaxCustomVehiclesPerPlayer} custom vehicles. Use cdveh first");
                        }
                    }

                    Vector3 position;
                    Quaternion rotation;
                    Transform reference = pedTransform != null ? pedTransform : (Camera.main != null ? Camera.main.transform : null);
                    if (reference != null)
                    {
                        Vector3 fwd = reference.forward;
                        fwd.y = 0f;
                        if (fwd.sqrMagnitude < 0.001f)
                        {
                            fwd = Vector3.forward;
                        }
                        fwd.Normalize();
                        position = reference.position + fwd * 3.5f + Vector3.up * 0.6f;
                        rotation = Quaternion.LookRotation(fwd, Vector3.up);
                    }
                    else
                    {
                        position = new Vector3(0f, 1f, 5f);
                        rotation = Quaternion.identity;
                    }

                    var manager = GetManager();
                    CustomVehicleController vehicle;
                    if (manager != null)
                    {
                        vehicle = manager.SpawnVehicleAndDrive(definition, position, rotation);
                    }
                    else
                    {
                        var go = definition.BuildVehicle(position, rotation);
                        vehicle = go.GetComponent<CustomVehicleController>();
                    }

                    if (vehicle == null)
                    {
                        return CommandManager.ProcessCommandResult.Error("Failed to spawn custom vehicle");
                    }

                    if (player != null)
                    {
                        m_perPlayerVehicles[player].Add(vehicle);
                    }

                    return new CommandManager.ProcessCommandResult {response = $"Spawned custom vehicle '{definition.displayName}'"};
                }

                case "cgun":
                {
                    if (!TryResolveWeapon(argument, out var definition, out string error))
                    {
                        return CommandManager.ProcessCommandResult.Error(error);
                    }

                    var manager = GetManager();
                    CustomWeapon weapon = manager != null
                        ? manager.EquipWeaponByDefinition(definition)
                        : CustomContentManager.EquipWeapon(definition, Camera.main != null ? Camera.main.transform : null);

                    if (weapon == null)
                    {
                        return CommandManager.ProcessCommandResult.Error("No camera available to equip custom weapon");
                    }

                    return new CommandManager.ProcessCommandResult {response = $"Equipped '{definition.displayName}'"};
                }

                case "cdveh":
                {
                    var manager = GetManager();
                    if (manager != null)
                    {
                        manager.DespawnAllVehicles();
                    }
                    else
                    {
                        foreach (var pair in m_perPlayerVehicles)
                        {
                            pair.Value.RemoveDeadObjects();
                            foreach (var v in pair.Value)
                            {
                                if (v != null)
                                {
                                    Object.Destroy(v.gameObject);
                                }
                            }
                            pair.Value.Clear();
                        }
                    }
                    if (context.player != null && m_perPlayerVehicles.ContainsKey(context.player))
                    {
                        m_perPlayerVehicles[context.player].Clear();
                    }
                    return new CommandManager.ProcessCommandResult {response = "Removed your custom vehicles"};
                }

                case "cvehlist":
                {
                    var manager = GetManager();
                    if (manager == null || manager.vehicleDefinitions == null || manager.vehicleDefinitions.Count == 0)
                    {
                        return CommandManager.ProcessCommandResult.Error("No custom vehicle definitions available");
                    }
                    var names = new List<string>();
                    for (int i = 0; i < manager.vehicleDefinitions.Count; i++)
                    {
                        var def = manager.vehicleDefinitions[i];
                        names.Add($"{i}={def != null ? def.displayName : "?"}");
                    }
                    return new CommandManager.ProcessCommandResult {response = "Custom vehicles: " + string.Join(", ", names)};
                }

                case "cgunlist":
                {
                    var manager = GetManager();
                    if (manager == null || manager.weaponDefinitions == null || manager.weaponDefinitions.Count == 0)
                    {
                        return CommandManager.ProcessCommandResult.Error("No custom weapon definitions available");
                    }
                    var names = new List<string>();
                    for (int i = 0; i < manager.weaponDefinitions.Count; i++)
                    {
                        var def = manager.weaponDefinitions[i];
                        names.Add($"{i}={def != null ? def.displayName : "?"}");
                    }
                    return new CommandManager.ProcessCommandResult {response = "Custom weapons: " + string.Join(", ", names)};
                }

                default:
                    return CommandManager.ProcessCommandResult.UnknownCommand;
            }
        }
    }
}
