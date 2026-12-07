
using System;
using System.Linq;
using System.Collections.Generic;

class CombatService
{
    public static (bool Victory, bool Escaped, bool PlayerDefeated)
        StartCombat(
            Player player,
            Enemy enemy,
            AdventureHistory history,
            string location = "Unknown")
    {
        if (player == null)
            throw new ArgumentNullException(nameof(player));

        if (enemy == null)
            throw new ArgumentNullException(nameof(enemy));

        if (history == null)
            throw new ArgumentNullException(nameof(history));

        int startingHealth = player.Health;
        decimal startingCoins = player.Coins;

        // Tiger quest must be started before fighting the Tiger.
        if (enemy is TigerEnemy)
        {
            Quest? tigerQuest = player.QuestJournal.FindQuest(3);

            if (tigerQuest == null ||
                tigerQuest.Status != QuestStatus.InProgress)
            {
                Console.WriteLine(
                    "Start the 'Defeat the Tiger' quest before this battle.");

                return (false, false, false);
            }
        }

        // Final quest must be started before fighting the Guardian.
        if (enemy is TempleGuardianEnemy)
        {
            Quest? finalQuest = player.QuestJournal.FindQuest(4);

            if (finalQuest == null ||
                finalQuest.Status != QuestStatus.InProgress)
            {
                Console.WriteLine(
                    "You must start the 'Enter Lost Temple' quest first.");

                return (false, false, false);
            }
        }

        if (player.Health <= 0)
        {
            Console.WriteLine("You cannot fight with zero health.");
            return (false, false, true);
        }

        Console.WriteLine("\n========== BATTLE START ==========");
        Console.WriteLine($"An enemy appeared: {enemy.Name}!");
        Console.WriteLine($"Enemy Health: {enemy.Health}");
        Console.WriteLine($"Your Health: {player.Health}");

        while (enemy.IsAlive && player.Health > 0)
        {
            Console.WriteLine("\n========== COMBAT MENU ==========");
            Console.WriteLine("1. Attack");
            Console.WriteLine("2. Use Healing Item");
            Console.WriteLine("3. Escape");

            Console.Write("Enter your choice: ");
            string? choice = Console.ReadLine();

            bool turnTaken = false;

            switch (choice)
            {
                case "1":
                    int attackDamage =
                        10 + player.Equipment.GetAttackBonus();

                    enemy.TakeDamage(attackDamage);

                    Console.WriteLine(
                        $"You attacked {enemy.Name} for {attackDamage} damage!");

                    Console.WriteLine(
                        $"{enemy.Name} remaining health: {enemy.Health}");

                    turnTaken = true;
                    break;

                case "2":
                    turnTaken = UseHealingItem(
                        player, history, location);

                    break;

                case "3":
                    Console.WriteLine("You escaped from the battle!");
                    Console.WriteLine(
                        "No victory rewards were received.");

                    history.AddRecord(
                        DateTime.Now,
                        "Combat",
                        location,
                        enemy.Name,
                        null,
                        0m,
                        startingHealth - player.Health,
                        "Escaped from battle");

                    return (false, true, false);

                default:
                    Console.WriteLine("Invalid choice. Try again.");
                    break;
            }

            // Invalid menu choices do not give the enemy a free attack.
            if (!turnTaken)
                continue;

            // Enemy attacks only if it is still alive.
            if (enemy.IsAlive && player.Health > 0)
            {
                IAttackable attackableEnemy = enemy;
                attackableEnemy.Attack(player);
            }
        }

        // Player lost the battle.
        if (player.Health <= 0)
        {
            Console.WriteLine("\nYou have been defeated!");

            history.AddRecord(
                DateTime.Now,
                "Combat",
                location,
                enemy.Name,
                null,
                0m,
                startingHealth - player.Health,
                "Defeated by enemy");

            return (false, false, true);
        }

        // Player defeated the enemy.
        Console.WriteLine($"\nYou defeated {enemy.Name}!");

        if (enemy.RewardCoins > 0)
        {
            player.EarnCoins(enemy.RewardCoins);

            Console.WriteLine(
                $"You earned {enemy.RewardCoins} coins.");
        }

        if (enemy.RewardExperience > 0)
        {
            int previousLevel = player.Level;

            player.AddExperience(enemy.RewardExperience);

            if (player.Level > previousLevel)
            {
                history.AddRecord(
                    DateTime.Now,
                    "Level Up",
                    location,
                    enemy.Name,
                    null,
                    0m,
                    0,
                    $"Reached level {player.Level}");
            }

            Console.WriteLine(
                $"You earned {enemy.RewardExperience} XP.");
        }

        // Record the battle before quest completion rewards are added.
        history.AddRecord(
            DateTime.Now,
            "Combat",
            location,
            enemy.Name,
            null,
            player.Coins - startingCoins,
            startingHealth - player.Health,
            "Victory");

        // Complete the Tiger quest after defeating the Tiger.
        if (enemy is TigerEnemy)
        {
            player.QuestJournal.CompleteQuest(
                3, DateTime.Now, player, history);
        }

        // Complete the final quest after defeating the Guardian.
        if (enemy is TempleGuardianEnemy)
        {
            player.QuestJournal.CompleteQuest(
                4, DateTime.Now, player, history);

            Console.WriteLine(
                "The Temple Guardian has been defeated!");
        }

        return (true, false, false);
    }

    private static bool UseHealingItem(
        Player player,
        AdventureHistory history,
        string location)
    {
        List<Item> usableItems = player.Inventory.Items
            .Where(item => item is IUsable)
            .ToList();

        if (usableItems.Count == 0)
        {
            Console.WriteLine(
                "You don't have any usable healing items.");

            return false;
        }

        Console.WriteLine("\nAvailable usable items:");

        foreach (Item item in usableItems)
        {
            Console.WriteLine(
                $"ID: {item.Id} | {item.Name} | Quantity: {item.Quantity}");
        }

        Console.Write("Enter the item ID to use: ");

        if (!int.TryParse(Console.ReadLine(), out int itemId))
        {
            Console.WriteLine("Invalid item ID.");
            return false;
        }

        Item? selectedItem = player.Inventory.FindById(itemId);

        if (selectedItem is not IUsable usableItem)
        {
            Console.WriteLine(
                "That item is not a usable item in your inventory.");

            return false;
        }

        // Capture health before using the item.
        int previousHealth = player.Health;

        if (!usableItem.Use(player))
        {
            Console.WriteLine(
                "You cannot use this item right now.");

            return false;
        }

        // Remove one item only after successful use.
        player.Inventory.RemoveQuantity(itemId, 1);

        int healthRestored = player.Health - previousHealth;

        history.AddRecord(
            DateTime.Now,
            "Item Use",
            location,
            null,
            null,
            0m,
            0,
            $"Used {selectedItem.Name}; healed {healthRestored} health");

        Console.WriteLine(
            $"You used {selectedItem.Name}.");

        Console.WriteLine(
            $"Your current health: {player.Health}");

        return true;
    }
}
