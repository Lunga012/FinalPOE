using System;
using System.Text.RegularExpressions;

namespace CybersecurityBot
{
    public enum NlpIntent
    {
        None,
        AddTask,
        StartQuiz,
        ShowLog,
        ShowTasks,
        Help,
        Exit
    }

    public class NlpResult
    {
        public NlpIntent Intent { get; set; }
        public string TaskTitle { get; set; }
        public string TaskDescription { get; set; }
        public DateTime? ReminderDate { get; set; }
        public string DateExpression { get; set; }
        public string RawInput { get; set; }

        public NlpResult(NlpIntent intent, string rawInput)
        {
            Intent = intent;
            RawInput = rawInput;
        }
    }

    public static class NlpProcessor
    {
        public static NlpResult ParseInput(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return new NlpResult(NlpIntent.None, input);

            string cleanInput = input.Trim();
            // Remove ending punctuation
            cleanInput = Regex.Replace(cleanInput, @"[?.,!]$", "").Trim();
            string lowerInput = cleanInput.ToLower();

            // 1. Exit intent
            if (lowerInput == "exit" || lowerInput == "quit" || lowerInput == "goodbye" || 
                lowerInput == "bye" || lowerInput == "close" || lowerInput == "quit application")
            {
                return new NlpResult(NlpIntent.Exit, input);
            }

            // 2. Quiz intent
            if (lowerInput.Contains("start quiz") || lowerInput.Contains("play quiz") || 
                lowerInput.Contains("start game") || lowerInput.Contains("quiz game") || 
                lowerInput.Contains("play game") || lowerInput.Contains("take a quiz") ||
                lowerInput.Contains("test me") || lowerInput.Contains("cybersecurity quiz") ||
                lowerInput == "quiz" || lowerInput == "game" || lowerInput == "questions")
            {
                return new NlpResult(NlpIntent.StartQuiz, input);
            }

            // 3. Log intent
            if (lowerInput.Contains("show activity log") || lowerInput.Contains("show log") || 
                lowerInput.Contains("view activity log") || lowerInput.Contains("view log") || 
                lowerInput.Contains("what have you done for me") || lowerInput.Contains("activity log") ||
                lowerInput.Contains("my actions") || lowerInput.Contains("recent actions") ||
                lowerInput.Contains("summary of actions") || lowerInput.Contains("what did you do"))
            {
                return new NlpResult(NlpIntent.ShowLog, input);
            }

            // 4. Tasks listing intent
            if (lowerInput.Contains("show tasks") || lowerInput.Contains("show my tasks") || 
                lowerInput.Contains("list tasks") || lowerInput.Contains("view tasks") || 
                lowerInput.Contains("get tasks") || lowerInput == "tasks" || lowerInput == "my tasks")
            {
                return new NlpResult(NlpIntent.ShowTasks, input);
            }

            // 5. Help intent
            if (lowerInput == "help" || lowerInput == "what can i ask you about" || 
                lowerInput.Contains("what can you do") || lowerInput.Contains("commands") ||
                lowerInput.Contains("how does this work") || lowerInput.Contains("what are the features"))
            {
                return new NlpResult(NlpIntent.Help, input);
            }

            // 6. Add Task / Reminder intent
            // Parse date expressions first
            string dateExpression = null;
            DateTime? reminderDate = null;

            if (lowerInput.Contains("tomorrow"))
            {
                dateExpression = "tomorrow";
                reminderDate = DateTime.Today.AddDays(1).AddHours(9); // Default 9 AM tomorrow
            }
            else if (Regex.IsMatch(lowerInput, @"\bin (\d+) days?\b"))
            {
                var match = Regex.Match(lowerInput, @"\bin (\d+) days?\b");
                int days = int.Parse(match.Groups[1].Value);
                dateExpression = $"in {days} days";
                reminderDate = DateTime.Today.AddDays(days).AddHours(9);
            }
            else if (Regex.IsMatch(lowerInput, @"\bin (\d+) hours?\b"))
            {
                var match = Regex.Match(lowerInput, @"\bin (\d+) hours?\b");
                int hours = int.Parse(match.Groups[1].Value);
                dateExpression = $"in {hours} hours";
                reminderDate = DateTime.Now.AddHours(hours);
            }
            else if (lowerInput.Contains("next week"))
            {
                dateExpression = "next week";
                reminderDate = DateTime.Today.AddDays(7).AddHours(9);
            }

            // Remove date expression from text to help isolate the task title
            string textWithoutDate = cleanInput;
            if (dateExpression != null)
            {
                textWithoutDate = Regex.Replace(textWithoutDate, @"\b" + Regex.Escape(dateExpression) + @"\b", "", RegexOptions.IgnoreCase).Trim();
                // Clean trailing prepositions (e.g. "on", "for", "at", "in")
                textWithoutDate = Regex.Replace(textWithoutDate, @"\s+(?:on|for|at|in)$", "", RegexOptions.IgnoreCase).Trim();
            }

            string lowerWithoutDate = textWithoutDate.ToLower();
            bool isAddTask = false;
            string taskTitle = "";

            // Pattern 1: Add/create task to [Title]
            var m1 = Regex.Match(lowerWithoutDate, @"^(?:can you\s+)?(?:add|create|new|schedule)(?:\s+a)?\s+task\s+to\s+(.+)$", RegexOptions.IgnoreCase);
            if (m1.Success)
            {
                isAddTask = true;
                taskTitle = textWithoutDate.Substring(m1.Groups[1].Index, m1.Groups[1].Length).Trim();
            }
            // Pattern 2: Remind me/set/add reminder to [Title]
            else if (Regex.IsMatch(lowerWithoutDate, @"^(?:can you\s+)?(?:remind me|add a reminder|add reminder|set a reminder|set reminder)\s+to\s+(.+)$", RegexOptions.IgnoreCase))
            {
                var m = Regex.Match(lowerWithoutDate, @"^(?:can you\s+)?(?:remind me|add a reminder|add reminder|set a reminder|set reminder)\s+to\s+(.+)$", RegexOptions.IgnoreCase);
                isAddTask = true;
                taskTitle = textWithoutDate.Substring(m.Groups[1].Index, m.Groups[1].Length).Trim();
            }
            // Pattern 3: Set/add reminder for [Title]
            else if (Regex.IsMatch(lowerWithoutDate, @"^(?:can you\s+)?(?:set a reminder|set reminder|add a reminder|add reminder)\s+for\s+(.+)$", RegexOptions.IgnoreCase))
            {
                var m = Regex.Match(lowerWithoutDate, @"^(?:can you\s+)?(?:set a reminder|set reminder|add a reminder|add reminder)\s+for\s+(.+)$", RegexOptions.IgnoreCase);
                isAddTask = true;
                taskTitle = textWithoutDate.Substring(m.Groups[1].Index, m.Groups[1].Length).Trim();
            }
            // Pattern 4: Add task - [Title] / Add task: [Title]
            else if (Regex.IsMatch(lowerWithoutDate, @"^(?:add|create|new|schedule)\s+task\s*[:-]\s*(.+)$", RegexOptions.IgnoreCase))
            {
                var m = Regex.Match(lowerWithoutDate, @"^(?:add|create|new|schedule)\s+task\s*[:-]\s*(.+)$", RegexOptions.IgnoreCase);
                isAddTask = true;
                taskTitle = textWithoutDate.Substring(m.Groups[1].Index, m.Groups[1].Length).Trim();
            }
            // Pattern 5: Add/create task [Title]
            else if (Regex.IsMatch(lowerWithoutDate, @"^(?:add|create|new|schedule)\s+task\s+(.+)$", RegexOptions.IgnoreCase))
            {
                var m = Regex.Match(lowerWithoutDate, @"^(?:add|create|new|schedule)\s+task\s+(.+)$", RegexOptions.IgnoreCase);
                isAddTask = true;
                taskTitle = textWithoutDate.Substring(m.Groups[1].Index, m.Groups[1].Length).Trim();
            }
            // Pattern 6: Remind me [Title]
            else if (Regex.IsMatch(lowerWithoutDate, @"^(?:can you\s+)?remind me\s+(.+)$", RegexOptions.IgnoreCase))
            {
                var m = Regex.Match(lowerWithoutDate, @"^(?:can you\s+)?remind me\s+(.+)$", RegexOptions.IgnoreCase);
                isAddTask = true;
                taskTitle = textWithoutDate.Substring(m.Groups[1].Index, m.Groups[1].Length).Trim();
            }
            // Fallback: If contains "task", "reminder", or "remind" and wasn't handled by above
            else if (lowerWithoutDate.Contains("task") || lowerWithoutDate.Contains("reminder") || lowerWithoutDate.Contains("remind"))
            {
                isAddTask = true;
                // Clean the title by removing typical action verbs and keywords
                string cleaned = textWithoutDate;
                cleaned = Regex.Replace(cleaned, @"\b(?:task|reminder|remind|todo|please|can you|add|create|set)\b", "", RegexOptions.IgnoreCase).Trim();
                cleaned = Regex.Replace(cleaned, @"^(?:to|for)\s+", "", RegexOptions.IgnoreCase).Trim();
                taskTitle = cleaned;
            }

            if (isAddTask)
            {
                // Format the title: Capitalize first letter
                if (taskTitle.Length > 0)
                {
                    taskTitle = char.ToUpper(taskTitle[0]) + taskTitle.Substring(1);
                }
                else
                {
                    taskTitle = "Cybersecurity Task";
                }

                // Clean trailing punctuation or trailing words
                taskTitle = Regex.Replace(taskTitle, @"[?.,!]$", "").Trim();

                string taskDesc;
                if (taskTitle.ToLower().Contains("privacy"))
                {
                    taskDesc = "Review account privacy settings to ensure your data is protected.";
                }
                else if (taskTitle.ToLower().Contains("password"))
                {
                    taskDesc = "Update password using a strong mix of letters, numbers, and symbols.";
                }
                else if (taskTitle.ToLower().Contains("two-factor") || taskTitle.ToLower().Contains("2fa"))
                {
                    taskDesc = "Enable two-factor authentication to secure the account with an extra verification layer.";
                }
                else if (taskTitle.ToLower().Contains("phishing") || taskTitle.ToLower().Contains("email"))
                {
                    taskDesc = "Inspect suspicious emails for unusual addresses and avoid clicking links.";
                }
                else
                {
                    taskDesc = $"Perform cybersecurity review: {taskTitle}.";
                }

                return new NlpResult(NlpIntent.AddTask, input)
                {
                    TaskTitle = taskTitle,
                    TaskDescription = taskDesc,
                    ReminderDate = reminderDate,
                    DateExpression = dateExpression
                };
            }

            return new NlpResult(NlpIntent.None, input);
        }
    }
}
