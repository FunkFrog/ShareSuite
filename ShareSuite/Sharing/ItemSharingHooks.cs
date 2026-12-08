using HG;
using MonoMod.Cil;
using R2API.Utils;
using RoR2;
using ShareSuite.Networking;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.Timeline;
using Random = UnityEngine.Random;

namespace ShareSuite
{
    public class DropletLock
    {
        public bool lockDroplet = false;
        public int dropletCount = 0;
        public int dropletLimit = 0;
        public Vector3 spawnerPosition = Vector3.zero;

        public void Reset()
        {
            lockDroplet = false;
            dropletCount = 0;
            dropletLimit = 0;
            spawnerPosition = Vector3.zero;
        }
    }
    public static class ItemSharingHooks
    {
        private static bool _itemLock = false;
        private static DropletLock _shrineLock = new DropletLock();
        private static DropletLock _hexCauldronLock = new DropletLock();

        private static readonly List<CostTypeIndex> PrinterCosts = new List<CostTypeIndex>
        {
            CostTypeIndex.WhiteItem,
            CostTypeIndex.GreenItem,
            CostTypeIndex.RedItem,
            CostTypeIndex.BossItem,
            CostTypeIndex.LunarItemOrEquipment
        };

        public static void UnHook()
        {
            On.RoR2.PurchaseInteraction.OnInteractionBegin -= OnShopPurchase;
            On.RoR2.ShopTerminalBehavior.DropPickup_bool -= OnPurchaseDrop;
            On.RoR2.GenericPickupController.AttemptGrant -= OnGrantItem;
            On.EntityStates.ScavBackpack.Opening.OnEnter -= OnScavengerDrop;
            On.RoR2.Chat.PlayerPickupChatMessage.ConstructChatString -= FixZeroItemCount;
            // On.EntityStates.Scrapper.ScrappingToIdle.OnEnter -= ScrappingToIdle_OnEnter;
            // On.RoR2.PickupCatalog.FindPickupIndex_string -= ItemLock;
            On.RoR2.HalcyoniteShrineInteractable.DropRewards -= HalcyoniteShrineDropRewards;
            On.EntityStates.HallowedCauldron.DrainingItems.CreatePotentialServer -= HexCauldronDrop;
            On.EntityStates.HallowedCauldron.DrainingItems.TakeItemServer -= HexCauldronItemYoink;
            On.RoR2.PickupDropletController.CreatePickupDroplet_CreatePickupInfo_Vector3_Vector3 -= DropletLockHandler;


            On.RoR2.PickupPickerController.AttemptGrantPickupDirectly -= OnGrantItemDirectly;



            IL.RoR2.ArenaMissionController.EndRound -= ArenaDropEnable;
            IL.RoR2.InfiniteTowerWaveController.DropRewards -= SimulacrumArenaDropEnable;
            //IL.RoR2.GenericPickupController.AttemptGrant -= RemoveDefaultPickupMessage;
        }

        public static void Hook()
        {
            Log.Debug("Sharesuite: Hooking itemsharing");
            On.RoR2.PurchaseInteraction.OnInteractionBegin += OnShopPurchase;
            On.RoR2.ShopTerminalBehavior.DropPickup_bool += OnPurchaseDrop;
            On.RoR2.GenericPickupController.AttemptGrant += OnGrantItem;
            On.EntityStates.ScavBackpack.Opening.OnEnter += OnScavengerDrop;
            On.RoR2.Chat.PlayerPickupChatMessage.ConstructChatString += FixZeroItemCount;
            // On.EntityStates.Scrapper.ScrappingToIdle.OnEnter += ScrappingToIdle_OnEnter;
            // On.RoR2.PickupCatalog.FindPickupIndex_string += ItemLock;
            On.RoR2.HalcyoniteShrineInteractable.DropRewards += HalcyoniteShrineDropRewards;
            On.EntityStates.HallowedCauldron.DrainingItems.CreatePotentialServer += HexCauldronDrop;
            On.EntityStates.HallowedCauldron.DrainingItems.TakeItemServer += HexCauldronItemYoink;
            On.RoR2.PickupDropletController.CreatePickupDroplet_CreatePickupInfo_Vector3_Vector3 += DropletLockHandler;


            On.RoR2.PickupPickerController.AttemptGrantPickupDirectly += OnGrantItemDirectly;

            if (ShareSuite.OverrideVoidFieldLootScalingEnabled.Value)
            {
                IL.RoR2.ArenaMissionController.EndRound += ArenaDropEnable;
                IL.RoR2.InfiniteTowerWaveController.DropRewards += SimulacrumArenaDropEnable;
            }

            //if (ShareSuite.RichMessagesEnabled.Value) IL.RoR2.GenericPickupController.AttemptGrant += RemoveDefaultPickupMessage;
        }

        // private static PickupIndex ItemLock(On.RoR2.PickupCatalog.orig_FindPickupIndex_string orig, string pickupName)
        // {
        //     // This is a bit of a dubious hook, but it enables really nice interaction with the scrapper, where we add
        //     // an item every time the scrapper finishes its animation.

        //     #region Cauldronfix

        //     if (_itemLock)
        //     {
        //         _itemLock = false;
        //         return orig("This is not an item!");
        //     }

        //     return orig(pickupName);

        //     #endregion
        // }

        // private static void ScrappingToIdle_OnEnter(On.EntityStates.Scrapper.ScrappingToIdle.orig_OnEnter orig,
        //     ScrappingToIdle self)
        // {
        //     if (!(ShareSuite.PrinterCauldronFixEnabled.Value && NetworkServer.active && GeneralHooks.IsMultiplayer()))
        //     {
        //         orig(self);
        //         return;
        //     }

        //     _itemLock = true;
        //     orig(self);

        //     var scrapperController =
        //         GetInstanceField(typeof(ScrapperBaseState), self, "scrapperController") as ScrapperController;

        //     Log.Debug(scrapperController);
        //     Log.Debug(_itemLock);
        //     if (scrapperController)
        //     {
        //         var pickupIndex = PickupIndex.none;
        //         var itemDef = ItemCatalog.GetItemDef((ItemIndex) GetInstanceField(typeof(ScrapperController),
        //             scrapperController, "_lastScrappedItemIndex"));
        //         if (itemDef != null)
        //         {
        //             switch (itemDef.tier)
        //             {
        //                 case ItemTier.Tier1:
        //                     pickupIndex = PickupCatalog.FindPickupIndex("ItemIndex.ScrapWhite");
        //                     break;
        //                 case ItemTier.Tier2:
        //                     pickupIndex = PickupCatalog.FindPickupIndex("ItemIndex.ScrapGreen");
        //                     break;
        //                 case ItemTier.Tier3:
        //                     pickupIndex = PickupCatalog.FindPickupIndex("ItemIndex.ScrapRed");
        //                     break;
        //                 case ItemTier.Boss:
        //                     pickupIndex = PickupCatalog.FindPickupIndex("ItemIndex.ScrapYellow");
        //                     break;
        //             }
        //         }

        //         if (pickupIndex == PickupIndex.none) return;

        //         var interactor =
        //             GetInstanceField(typeof(ScrapperController), scrapperController, "interactor") as Interactor;
        //         Log.Debug("Interactor Established");

        //         var pickupDef = PickupCatalog.GetPickupDef(pickupIndex);

        //         if (!interactor) return;

        //         SetInstanceField(typeof(ScrappingToIdle), self, "foundValidScrap", true);
        //         var component = interactor.GetComponent<CharacterBody>();
        //         HandleGiveItem(component.master, pickupDef);
        //         ChatHandler.SendRichCauldronMessage(component.inventory.GetComponent<CharacterMaster>(), pickupIndex);

        //         var itemsEaten = (int) GetInstanceField(typeof(ScrapperController), scrapperController, "_itemsEaten");
        //         SetInstanceField(typeof(ScrapperController), scrapperController, "_itemsEaten", itemsEaten - 1);
        //     }
        // }

        private static void OnGrantItem(On.RoR2.GenericPickupController.orig_AttemptGrant orig,
            GenericPickupController self, CharacterBody body)
        {
            var item = PickupCatalog.GetPickupDef(self.pickupIndex);
            var itemDef = ItemCatalog.GetItemDef(item.itemIndex);
            var randomizedPlayerDict = new Dictionary<CharacterMaster, PickupDef>();

            // If the player is dead, they might not have a body. The game uses inventory.GetComponent, avoiding the issue entirely.
            var master = body?.master ?? body.inventory?.GetComponent<CharacterMaster>();

            var activeScene = SceneManager.GetActiveScene();
            if (activeScene != null)
            {
                Log.Debug($"ActiveScene: {activeScene.name}");
            }
            else
            {
                Log.Debug($"ActiveScene is null?");
            }

            if (activeScene.name == "computationalexchange")
            {
                Log.Debug("Sharesuite: Computational Exchange detected, skipping item sharing.");
                orig(self, body);
                return;
            }
            if (!Blacklist.HasItem(item.itemIndex)
                && NetworkServer.active
                && GeneralHooks.IsMultiplayer()
                && IsValidItemPickup(self.pickupIndex)
                && IsValidPickupObject(self, body)
                && (!self.pickup.isTempItem ||
                    ShareSuite.TemporaryItemsShared
                        .Value) // Don't share the item with anyone else if the item is temporary unless TemporaryItemsShared is enabled
                && (!self.pickup.isRental ||
                    ShareSuite.EtherealItemsShared
                        .Value)) // Don't share the item with anyone else if the item is rental unless EtherealItemsShared is enabled
            {
                if (ShareSuite.RandomizeSharedPickups.Value)
                {
                    randomizedPlayerDict.Add(master, item);
                }

                foreach (var player in PlayerCharacterMasterController.instances
                             .Select(p => p.master))
                {
                    // Do not reward dead players if not required
                    if (!ShareSuite.DeadPlayersGetItems.Value && IsDeadAndNotADrone(player)) continue;

                    // Do not give an additional item to the player who picked it up.
                    if (player.inventory == body.inventory)
                    {
                        // Do not send the message to unlock if it's the local player.
                        if (player.isLocalPlayer) continue;

                        NetworkHandler.SendItemPickupMessage(
                            player.playerCharacterMasterController.networkUser.connectionToClient.connectionId,
                            item.pickupIndex);

                        continue;
                    }

                    if (ShareSuite.RandomizeSharedPickups.Value)
                    {
                        var pickupIndex = GetRandomItemOfTier(itemDef.tier, item.pickupIndex);
                        if (pickupIndex == null)
                        {
                            // Could not find any not blacklisted item in that tier. You get nothing! Good day, sir!
                            continue;
                        }

                        var giveItem = PickupCatalog.GetPickupDef(pickupIndex.Value);

                        HandleGiveItem(player, giveItem, self.pickup.isTempItem, self.pickup.isRental);
                        // Alternative: Only show pickup text for yourself
                        // var givePickupDef = PickupCatalog.GetPickupDef(givePickupIndex);
                        // Chat.AddPickupMessage(body, givePickupDef.nameToken, givePickupDef.baseColor, 1);

                        // Legacy -- old normal pickup message handler
                        //SendPickupMessage(player, giveItem);

                        randomizedPlayerDict.Add(player, giveItem);
                    }
                    // Otherwise give everyone the same item
                    else
                    {
                        HandleGiveItem(player, item, self.pickup.isTempItem, self.pickup.isRental);
                    }
                }

                if (ShareSuite.RandomizeSharedPickups.Value)
                {
                    orig(self, body);
                    ChatHandler.SendRichRandomizedPickupMessage(master, item, randomizedPlayerDict,
                        self.pickup.isTempItem, self.pickup.isRental);
                    return;
                }
            }

            orig(self, body);

            ChatHandler.SendRichPickupMessage(master, item, self.pickup.isTempItem, self.pickup.isRental);

            // ReSharper disable once PossibleNullReferenceException
            HandleRichMessageUnlockAndNotification(master, item.pickupIndex);
        }

        public static void OnGrantItemDirectly(On.RoR2.PickupPickerController.orig_AttemptGrantPickupDirectly orig, PickupPickerController self, UniquePickup uniquePickup)
        {
            Log.Debug("Sharesuite: OnGrantItemDirectly triggered");
            var pickupDef = PickupCatalog.GetPickupDef(uniquePickup.pickupIndex);
            var itemDef = ItemCatalog.GetItemDef(pickupDef.itemIndex);
            var body = self.GetComponent<NetworkUIPromptController>().currentParticipantMaster.GetBody();

            if (!Blacklist.HasItem(pickupDef.itemIndex)
                && NetworkServer.active
                && GeneralHooks.IsMultiplayer()
                && IsValidItemPickup(uniquePickup.pickupIndex)
                && (!uniquePickup.isTempItem ||
                    ShareSuite.TemporaryItemsShared
                        .Value) // Don't share the item with anyone else if the item is temporary unless TemporaryItemsShared is enabled
                && (!uniquePickup.isRental ||
                    ShareSuite.EtherealItemsShared
                        .Value)) // Don't share the item with anyone else if the item is rental unless EtherealItemsShared is enabled
            {
                foreach (var player in PlayerCharacterMasterController.instances.Select(p => p.master))
                {
                    // Do not reward dead players if not required
                    if (!ShareSuite.DeadPlayersGetItems.Value && IsDeadAndNotADrone(player)) continue;
                    // Do not give an additional item to the player who picked it up.
                    if (player.inventory == body.inventory) continue;
                    HandleGiveItem(player, pickupDef, uniquePickup.isTempItem, uniquePickup.isRental);
                }
            }
            orig(self, uniquePickup);

            ChatHandler.SendRichPickupMessage(body.master, pickupDef, uniquePickup.isTempItem, uniquePickup.isRental);

            // ReSharper disable once PossibleNullReferenceException
            HandleRichMessageUnlockAndNotification(body.master, uniquePickup.pickupIndex);
        }

        public static void DropletLockHandler(On.RoR2.PickupDropletController.orig_CreatePickupDroplet_CreatePickupInfo_Vector3_Vector3 orig, GenericPickupController.CreatePickupInfo pickupInfo, Vector3 position, Vector3 velocity)
        {
            // For HalcyoniteShrineInteractable, we want to prevent the droplet from spawning if the lock is enabled. This is because the droplet will be spawned by the shrine itself, and we don't want to spawn a second one.
            if (_shrineLock.lockDroplet && _shrineLock.spawnerPosition == position) // Check position to ensure we're only locking the shrine's droplet and not other droplets.
            {
                Log.Debug("Sharesuite: DropletLockHandler for halcyonite shrine triggered");
                if (_shrineLock.dropletCount >= _shrineLock.dropletLimit)
                {
                    Log.Debug("Sharesuite: DropletLockHandler finished spawning, returning");
                    return;
                }
                else
                {
                    Log.Debug($"Sharesuite: DropletLockHandler spawning droplet [{_shrineLock.dropletCount + 1}/{_shrineLock.dropletLimit}]");
                    _shrineLock.dropletCount++;
                }
            }
            orig(pickupInfo, position, velocity);
            GameObject[] gameObjects = UnityEngine.Object.FindObjectsOfType<GameObject>();
            foreach (GameObject gameO in gameObjects)
            {
                if (gameO.name.Contains("HallowedGroupPotential")) {
                    Log.Debug($"ShareSuite: Found HallowedGroupPotentialPickup(Clone) at {gameO.transform.position}");
                }
            }
            GameObject hallowedPotentialPickup = gameObjects.FirstOrDefault(gameObject => gameObject.name == "HallowedGroupPotentialPickup(Clone)");

            if (hallowedPotentialPickup)
            {
                Log.Debug($"ShareSuite: Found HallowedGroupPotentialPickup(Clone) at {hallowedPotentialPickup.transform.position}");
            }
            else
            {
                Log.Debug($"ShareSuite: HallowedGroupPotentialPickup(Clone) not found. Scanned {gameObjects.Length} GameObjects.");
            }
            return;
        }

        private static void HalcyoniteShrineDropRewards(On.RoR2.HalcyoniteShrineInteractable.orig_DropRewards orig,
            HalcyoniteShrineInteractable self)
        {
            Log.Debug("Sharesuite: HalcyoniteShrineDropRewards triggered");
            if (!NetworkServer.active)
            {
                Log.Debug("Sharesuite: Not server, returning");
                orig(self);
                return;
            }
            
            if (!GeneralHooks.IsMultiplayer() || !ShareSuite.HalcyoniteShrineDropModified.Value)
            {
                Log.Debug("Sharesuite: Not multiplayer or HalcyoniteDropModified not enabled, returning");
                orig(self);
                return;
            }
            bool artifactCommandEnabled = RunArtifactManager.instance.IsArtifactEnabled(RoR2Content.Artifacts.Command);
            Log.Debug($"Sharesuite: artifactCommandEnabled: {artifactCommandEnabled}");

            var shrine = self.GetComponentInParent<HalcyoniteShrineInteractable>();
            if (!shrine)
            {
                orig(self);
                return;
            }
            var rewardOptionCount = shrine.GetFieldValue<int>("rewardOptionCount");
            var quantityIncreaseFromBuyIn = shrine.GetFieldValue<int>("quantityIncreaseFromBuyIn");
            Vector3 rewardOffset = shrine.GetFieldValue<Vector3>("rewardOffset");
#if DEBUG
            Log.Debug($"Sharesuite: rewardOptionCount: {rewardOptionCount}");
            Log.Debug($"Sharesuite: quantityIncreaseFromBuyIn: {quantityIncreaseFromBuyIn}");
            Log.Debug($"Sharesuite: Proposed rewardOptionCount: {rewardOptionCount / Run.instance.participatingPlayerCount}");
#endif
            Run run = Run.instance.AsValidOrNull<Run>();
            int participatingPlayerCount = run != null ? run.participatingPlayerCount : 0;
            if (participatingPlayerCount <= 0)
            {
                Log.Warning("Sharesuite: participatingPlayerCount is 0 or less. Meaning run is null?");
            }
            int num1 = participatingPlayerCount * quantityIncreaseFromBuyIn;
            int rewards = num1 * rewardOptionCount;

            // Normal item drop is num1 * rewardOptionCount, but we want to divide by the number of players to prevent multiple items from spawning.
            // This is not natively possible due to logic used in the game. So we create a lock to prevent the droplet from spawning multiple times.
            if (artifactCommandEnabled)
            {
                // We do -2 for every player as the game does this as well for artifact of command.
                rewards -= 2 * num1;
                // We divide it by playercount and round it up to the nearest whole number.
                rewards = (int) Math.Round((double) rewards / Run.instance.participatingPlayerCount, 0, MidpointRounding.AwayFromZero);
            }
            else
            {
                // Always spawn one . Normal is 1 Aurelionite fragment per player.
                rewards = 1;
            }
            Log.Debug($"Sharesuite: rewards: {rewards}");
            _shrineLock.lockDroplet = true;
            _shrineLock.dropletLimit = rewards;
            // Set the spawner position to the shrine's position plus the reward offset. This is used to ensure we're using the right droplet. Otherwise raceconditions might ocour.
            _shrineLock.spawnerPosition = self.gameObject.transform.position + rewardOffset;
            orig(self);
            Log.Debug($"ShareSuite: Finished spawning rewards");
            _shrineLock.Reset();
        }

        // When using command the items are shared per default. This is fine. When not using command the Hallowed Potional loot choices are immediatly added to the players inventory. 
        // Resulting in the items not being shared. We wanted this shared as well.
        public static void HexCauldronDrop(On.EntityStates.HallowedCauldron.DrainingItems.orig_CreatePotentialServer orig, EntityStates.HallowedCauldron.DrainingItems self)
        {
            Log.Debug("Sharesuite: HexCauldronDrop triggered");
            if (!NetworkServer.active)
            {
                Log.Debug("Sharesuite: Not server, returning");
                orig(self);
                return;
            }
            if (!GeneralHooks.IsMultiplayer() || !ShareSuite.HexCauldronDropModified.Value)
            {
                Log.Debug("Sharesuite: Not multiplayer or HexCauldronDropModified not enabled, returning");
                orig(self);
                return;
            }

            // With artifact of command enabled, the items are shared. This is fine.
            bool artifactCommandEnabled = RunArtifactManager.instance.IsArtifactEnabled(RoR2Content.Artifacts.Command);
            if (artifactCommandEnabled)
            {
                Log.Debug("Sharesuite: Artifact Command is enabled, returning");
                orig(self);
                return;
            }
            _hexCauldronLock.lockDroplet = true;
            _hexCauldronLock.spawnerPosition = self.controller.dropOrigin.position;
            orig(self);
            _hexCauldronLock.Reset();
        }

        // Yoink items from all players when a player buys an item from the Hallowed Cauldron. This is to balance when hex items are shared.
        public static void HexCauldronItemYoink(On.EntityStates.HallowedCauldron.DrainingItems.orig_TakeItemServer orig, EntityStates.HallowedCauldron.DrainingItems self)
        {
            Log.Debug("Sharesuite: HexCauldronItemYoink triggered");
            if (!NetworkServer.active)
            {
                Log.Debug("Sharesuite: Not server, returning");
                orig(self);
                return;
            }
            if (!GeneralHooks.IsMultiplayer() || !ShareSuite.HexItemsShared.Value)
            {
                Log.Debug("Sharesuite: Not multiplayer or HexItemsShared not enabled, returning");
                orig(self);
                return;
            }
            orig(self);
            var players = PlayerCharacterMasterController.instances.Select(p => p.master).ToList();
            CharacterBody buyerBody = self.GetFieldValue<CharacterBody>("targetbody");
            players.ForEach(p =>
            {
                if (p != buyerBody.master)
                {
                    var inventory = p.inventory;
                    if (inventory)
                    {
                        var hexItems = inventory.itemAcquisitionOrder.Where(i => ItemCatalog.GetItemDef(i).tier == ItemTier.Hex).ToList();
                        if (hexItems.Count > 0)
                        {
                            var randomHexItem = hexItems[Random.Range(0, hexItems.Count)];
                            Log.Debug($"Sharesuite: Draining hex item {randomHexItem} from player {p.name}");
                            inventory.RemoveItemPermanent(randomHexItem);
                        }
                    }
                }
            });
        }

        public static bool IsDeadAndNotADrone(CharacterMaster master)
        {
            if (!master || !master.GetBody()) return true;
            return master.IsDeadAndOutOfLivesServer() && !master.GetBody().IsDrone;
        }

        private static string FixZeroItemCount(On.RoR2.Chat.PlayerPickupChatMessage.orig_ConstructChatString orig,
            Chat.PlayerPickupChatMessage self)
        {
            self.pickupQuantity = Math.Max(1u, self.pickupQuantity);
            return orig(self);
        }

        private static void OnPurchaseDrop(On.RoR2.ShopTerminalBehavior.orig_DropPickup_bool orig,
            ShopTerminalBehavior self,
            bool isDuplicated)
        {
            Log.Debug("Sharesuite: OnPurchaseDrop triggered");
            if (!NetworkServer.active)
            {
                Log.Debug("Sharesuite: Not server, returning");
                orig(self, isDuplicated);
                return;
            }

            var costType = self.GetComponent<PurchaseInteraction>().costType;
            Log.Debug("Sharesuite: CostType: " + costType);

            //If is valid drop and dupe fix not enabled, true -> we want the item to pop
            //if is valid drop and dupe fix is enabled, false -> item IS shared, we don't want the item to pop, PrinterCauldronFix should deal with this
            //if is not valid drop and dupe fix is not enabled, true -> item ISN'T shared, and dupe fix isn't enabled, we want to pop
            //if is not valid drop and dupe fix is enabled, false -> item ISN'T shared, dupe fix should catch, we don't want to pop

            Log.Debug("Sharesuite: Multiplayer: " + GeneralHooks.IsMultiplayer() + " | ValidItemPickup: " +
                      IsValidItemPickup(self.CurrentPickupIndex()) + " | PrinterCauldronFixEnabled: " +
                      ShareSuite.PrinterCauldronFixEnabled.Value);

            if (!GeneralHooks.IsMultiplayer() // is not multiplayer
                || !IsValidItemPickup(self.CurrentPickupIndex()) && !ShareSuite.PrinterCauldronFixEnabled.Value
                //if it's not a valid drop AND the dupe fix isn't enabled
                || self.itemTier == ItemTier.Lunar
                || costType == CostTypeIndex.Money
                || costType == CostTypeIndex.None)
            {
                Log.Debug("Sharesuite: Origin branch 1");
                orig(self, isDuplicated);
            }
            else if (!ShareSuite.PrinterCauldronFixEnabled.Value && PrinterCosts.Contains(costType))
            {
                Log.Debug("Sharesuite: Origin branch 2");
                orig(self, isDuplicated);
            }
        }

        private static void OnShopPurchase(On.RoR2.PurchaseInteraction.orig_OnInteractionBegin orig,
            PurchaseInteraction self, Interactor activator)
        {
            Log.Debug("Sharesuite: OnShopPurchase triggered");
            if (!self.CanBeAffordedByInteractor(activator)) return;

            if (!GeneralHooks.IsMultiplayer() || self.costType == CostTypeIndex.None)
            {
                orig(self, activator);
                return;
            }

            var shop = self.GetComponent<ShopTerminalBehavior>();

            #region PrinterCauldronfix

            if (PrinterCosts.Contains(self.costType))
            {
                Log.Debug("Sharesuite: PrinterCauldronfix branch");
                if (ShareSuite.PrinterCauldronFixEnabled.Value)
                {
                    var characterBody = activator.GetComponent<CharacterBody>();

                    var inventory = characterBody.inventory;

                    var item = PickupCatalog.GetPickupDef(shop.CurrentPickupIndex())?.itemIndex;

                    if (item == null) Log.Debug("ShareSuite: PickupCatalog is null.");
                    else
                    {
                        if (shop.gameObject.name.Contains("Duplicator"))
                        {
                            // 3D printers multiprint based on cost
                            HandleGiveItem(characterBody.master, PickupCatalog.GetPickupDef(shop.CurrentPickupIndex()),
                                false, false, self.cost);
                        }
                        else
                        {
                            Log.Debug("Sharesuite: handling give item");
                            // Defaulting to permanent item, as the game does not have temporary or rental items for shop purchases AFAIK.
                            // Cauldrons only give 1 item
                            HandleGiveItem(characterBody.master, PickupCatalog.GetPickupDef(shop.CurrentPickupIndex()),
                                false, false);
                        }
                    }

                    Log.Debug("Sharesuite: orig");
                    orig(self, activator);
                    Log.Debug("Sharesuite: rich cauldron message");
                    ChatHandler.SendRichCauldronMessage(inventory.GetComponent<CharacterMaster>(),
                        shop.CurrentPickupIndex());
                    return;
                }
            }

            #endregion Cauldronfix

            #region EquipmentDronefix

            if (ShareSuite.EquipmentShared.Value)
            {
                if (self.costType == CostTypeIndex.Equipment)
                {
                    Log.Debug("Sharesuite: equipment drone fix thing");
                    //todo check the amount removed is greater than or equal to 1 before doing this

                    orig(self, activator);
                    EquipmentSharingHooks.RemoveAllUnBlacklistedEquipment();
                }
            }

            #endregion

            Log.Debug("Sharesuite: ending orig call");
            orig(self, activator);
        }

        private static void OnScavengerDrop(On.EntityStates.ScavBackpack.Opening.orig_OnEnter orig,
            EntityStates.ScavBackpack.Opening self)
        {
            orig(self);
            ShareSuite.DefaultMaxScavItemDropCount = Math.Max(EntityStates.ScavBackpack.Opening.maxItemDropCount,
                ShareSuite.DefaultMaxScavItemDropCount);
            var chest = self.GetFieldValue<ChestBehavior>("chestBehavior");
            if (chest.tier1Chance > 0.0f)
            {
                var adjustedDrops =
                    Math.Max(
                        (int) Math.Ceiling((double) ShareSuite.DefaultMaxScavItemDropCount /
                                           Run.instance.participatingPlayerCount), 2);
                EntityStates.ScavBackpack.Opening.maxItemDropCount =
                    Math.Min(adjustedDrops, ShareSuite.DefaultMaxScavItemDropCount);
            }
            else
            {
                EntityStates.ScavBackpack.Opening.maxItemDropCount = ShareSuite.DefaultMaxScavItemDropCount;
            }
        }

        //Void Fields item fix
        public static void ArenaDropEnable(ILContext il)
        {
            var cursor = new ILCursor(il);

            cursor.GotoNext(
                x => x.MatchLdloc(1),
                x => x.MatchStloc(out _),
                x => x.MatchLdcR4(out _),
                x => x.MatchLdloc(out _)
            );
            cursor.Index++;
            cursor.EmitDelegate<Func<int, int>>(i => ShareSuite.VoidFieldLootCredit.Value);
        }

        //Simulacrum item fix
        public static void SimulacrumArenaDropEnable(ILContext il)
        {
            var cursor = new ILCursor(il);

            cursor.GotoNext(
                x => x.MatchLdloc(0),
                x => x.MatchStloc(1),
                x => x.MatchLdcR4(out _),
                x => x.MatchLdloc(1)
            );
            cursor.Index++;
            cursor.EmitDelegate<Func<int, int>>(i => ShareSuite.SimulacrumLootCredit.Value);
        }

        public static bool IsValidItemPickup(PickupIndex pickup)
        {
            var pickupDef = PickupCatalog.GetPickupDef(pickup);
            if (pickupDef != null && pickupDef.itemIndex != ItemIndex.None)
            {
                var itemDef = ItemCatalog.GetItemDef(pickupDef.itemIndex);
                switch (itemDef.tier)
                {
                    case ItemTier.Tier1:
                        return ShareSuite.WhiteItemsShared.Value;
                    case ItemTier.Tier2:
                        return ShareSuite.GreenItemsShared.Value;
                    case ItemTier.Tier3:
                        return ShareSuite.RedItemsShared.Value;
                    case ItemTier.Lunar:
                        return ShareSuite.LunarItemsShared.Value;
                    case ItemTier.Boss:
                        return ShareSuite.BossItemsShared.Value;
                    case ItemTier.VoidTier1:
                        return ShareSuite.VoidItemsShared.Value;
                    case ItemTier.VoidTier2:
                        return ShareSuite.VoidItemsShared.Value;
                    case ItemTier.VoidTier3:
                        return ShareSuite.VoidItemsShared.Value;
                    case ItemTier.VoidBoss:
                        return ShareSuite.VoidItemsShared.Value;
                    case ItemTier.Cursed: // Purple / Hallowed
                        return ShareSuite.HallowedItemsShared.Value;
                    case ItemTier.Page:
                        return ShareSuite.PageItemsShared.Value;
                    case ItemTier.Hex:
                        return ShareSuite.HexItemsShared.Value;
                    case ItemTier.NoTier:
                        break;
                    case ItemTier.AssignedAtRuntime:
                        return true;
                    default:
                        return false;
                }
            }

            if (pickupDef != null && pickupDef.equipmentIndex != EquipmentIndex.None)
            {
                // var equipdef = EquipmentCatalog.GetEquipmentDef(pickupdef.equipmentIndex);
                // Optional further checks ...
                return false;
            }

            return false;
        }

        public static event Func<GenericPickupController, CharacterBody, bool> AdditionalPickupValidityChecks;

        public static bool IsValidPickupObject(GenericPickupController pickup, CharacterBody picker)
        {
            if (AdditionalPickupValidityChecks == null)
                return true;
            var retv = true;
            foreach (Func<GenericPickupController, CharacterBody, bool> f in AdditionalPickupValidityChecks
                         .GetInvocationList())
                retv &= f(pickup, picker);
            return retv;
        }

        private static PickupIndex? GetRandomItemOfTier(ItemTier tier, PickupIndex orDefault)
        {
            switch (tier)
            {
                case ItemTier.Tier1:
                    return PickRandomOf(Blacklist.AvailableTier1DropList);
                case ItemTier.Tier2:
                    return PickRandomOf(Blacklist.AvailableTier2DropList);
                case ItemTier.Tier3:
                    return PickRandomOf(Blacklist.AvailableTier3DropList);
                case ItemTier.Lunar:
                    if (ShareSuite.LunarItemsRandomized.Value)
                        return PickRandomOf(Blacklist.AvailableLunarDropList);
                    break;
                case ItemTier.Boss:
                    if (ShareSuite.BossItemsRandomized.Value)
                        return PickRandomOf(Blacklist.AvailableBossDropList);
                    break;
                case ItemTier.VoidBoss:
                    if (ShareSuite.VoidItemsRandomized.Value)
                        return PickRandomOf(Blacklist.AvailableVoidDropList);
                    break;
                case ItemTier.VoidTier1:
                    if (ShareSuite.VoidItemsRandomized.Value)
                        return PickRandomOf(Blacklist.AvailableVoidDropList);
                    break;
                case ItemTier.VoidTier2:
                    if (ShareSuite.VoidItemsRandomized.Value)
                        return PickRandomOf(Blacklist.AvailableVoidDropList);
                    break;
                case ItemTier.VoidTier3:
                    if (ShareSuite.VoidItemsRandomized.Value)
                        return PickRandomOf(Blacklist.AvailableVoidDropList);
                    break;
            }

            var pickupDef = PickupCatalog.GetPickupDef(orDefault);
            if (Blacklist.HasItem(pickupDef.itemIndex))
                return null;
            return orDefault;
        }

        internal static object GetInstanceField(Type type, object instance, string fieldName)
        {
            var bindFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
                            | BindingFlags.Static | BindingFlags.GetField;
            var field = type.GetField(fieldName, bindFlags);
            return field.GetValue(instance);
        }

        internal static void SetInstanceField(Type type, object instance, string fieldName, object value)
        {
            var bindFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
                            | BindingFlags.Static;
            var field = type.GetField(fieldName, bindFlags);
            field.SetValue(instance, value);
        }

        private static T? PickRandomOf<T>(IList<T> collection) where T : struct =>
            collection.Count > 0
                ? collection[Random.Range(0, collection.Count)]
                : (T?) null;

        private static void HandleGiveItem(CharacterMaster characterMaster, PickupDef pickupDef, bool tempItem,
            bool rentalItem, int amount = 1)
        {
            if (tempItem && rentalItem)
            {
                Log.Debug("Both tempItem and rentalItem are true. The fudge? Resorting to temp item.");
                characterMaster.inventory.GiveItemTemp(pickupDef.itemIndex, amount);
            }
            else if (tempItem)
                characterMaster.inventory.GiveItemTemp(pickupDef.itemIndex, amount);
            else if (rentalItem)
                characterMaster.inventory.GiveItemRented(pickupDef.itemIndex, amount);
            else
                characterMaster.inventory.GiveItemPermanent(pickupDef.itemIndex, amount);


            var connectionId = characterMaster.playerCharacterMasterController.networkUser?.connectionToClient
                ?.connectionId;

            if (connectionId != null)
            {
                NetworkHandler.SendItemPickupMessage(connectionId.Value, pickupDef.pickupIndex);
            }
        }

        public static void HandleRichMessageUnlockAndNotification(CharacterMaster characterMaster,
            PickupIndex pickupIndex)
        {
            // No need if rich messages are disabled
            if (!ShareSuite.RichMessagesEnabled.Value || !characterMaster.isLocalPlayer)
            {
                return;
            }

            characterMaster.playerCharacterMasterController?.networkUser?.localUser?.userProfile.DiscoverPickup(
                pickupIndex);

            if (characterMaster.inventory.GetItemCount(PickupCatalog.GetPickupDef(pickupIndex).itemIndex) <= 1)
            {
                CharacterMasterNotificationQueue.PushPickupNotification(characterMaster, pickupIndex);
            }
        }
    }
}