using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Speech.Synthesis;
using System.Text.RegularExpressions;

namespace CybersecurityBot
{
    public partial class MainWindow : Window
    {
        private Dictionary<string, string> qaDictionary;
        private SpeechSynthesizer synthesizer;
        private DatabaseHelper dbHelper;
        private QuizEngine quizEngine;

        // Memory variables from Part 1 / Part 2 code
        private string lastTopic = null;
        private string userName = "User";
        private string topic = null;

        // Pending task/reminder for conversational state machine
        private int? pendingReminderTaskId = null;
        private string pendingReminderTaskTitle = null;

        public MainWindow()
        {
            InitializeComponent();
            InitializeSpeechSynthesis();
            
            // Connect Database
            try
            {
                dbHelper = new DatabaseHelper();
                if (dbHelper.IsSqliteActive())
                {
                    lblDBStatus.Text = "Database: SQLite (Local Fallback)";
                    lblDBStatus.Foreground = Brushes.Orange;
                }
                else
                {
                    lblDBStatus.Text = "Database: MySQL Connected";
                    lblDBStatus.Foreground = Brushes.LightGreen;
                }
            }
            catch (Exception ex)
            {
                lblDBStatus.Text = $"Database Error: {ex.Message}";
                lblDBStatus.Foreground = Brushes.Red;
            }

            quizEngine = new QuizEngine();

            InitializeBot();
            RefreshTaskList();
            RefreshLogList();

            // Run Startup Welcome Sequence
            RunWelcomeSequence();
        }

        private void RunWelcomeSequence()
        {
            AppendMessage("System", asciiBanner);

            // Welcome sequence adapted from Part 1
            PrintDivider();
            AppendMessage("Bot", "Welcome to the Cybersecurity Bot, I am here to help you stay safe online!");
            PrintDivider();

            // Dialog for name
            userName = PromptForName();
            lblUserWelcome.Text = $"User: {userName}";
            
            PrintDivider();
            AppendMessage("Bot", $"Welcome, {userName}! Let's begin your awareness journey.");
            PrintDivider();

            AppendMessage("System", "Type 'help' to see what I can do, or type 'exit' to quit.\n");
            
            if (dbHelper != null)
            {
                dbHelper.LogActivity($"Session started for user: {userName}");
            }
        }

        private string PromptForName()
        {
            Window1 nameDialog = new Window1("Please enter your name:");
            if (nameDialog.ShowDialog() == true)
            {
                string name = nameDialog.ResponseText.Trim();
                if (!string.IsNullOrEmpty(name))
                    return name;
            }
            return "User";
        }

        private void PrintDivider()
        {
            AppendMessage("System", "===============================================");
        }

        private void AppendMessage(string sender, string message)
        {
            // RichTextBox needs Paragraph blocks
            Paragraph para = new Paragraph();
            Run runSender = new Run($"{sender}: ");
            Run runMsg = new Run($"{message}{Environment.NewLine}");

            para.Inlines.Add(runSender);
            para.Inlines.Add(runMsg);

            if (sender == "Bot")
            {
                runSender.Foreground = Brushes.Green;
                runSender.FontWeight = FontWeights.Bold;
                runMsg.Foreground = Brushes.Green;
                runMsg.FontWeight = FontWeights.Bold;

                // Highlight personalized greeting
                if (message.Contains("Welcome"))
                {
                    runMsg.Background = Brushes.Yellow;
                    runMsg.Foreground = Brushes.Black;
                }

                Speak(message);
            }
            else if (sender == "System")
            {
                runSender.Foreground = Brushes.DarkGray;
                runSender.FontStyle = FontStyles.Italic;
                runMsg.Foreground = Brushes.DarkGray;
                runMsg.FontStyle = FontStyles.Italic;
            }
            else if (sender == "You")
            {
                runSender.Foreground = Brushes.SkyBlue;
                runSender.FontWeight = FontWeights.Bold;
                runMsg.Foreground = Brushes.White;
            }

            txtChat.Document.Blocks.Add(para);
            txtChat.ScrollToEnd();
        }

        private void InitializeSpeechSynthesis()
        {
            try
            {
                synthesizer = new SpeechSynthesizer();
                synthesizer.SelectVoiceByHints(VoiceGender.Male, VoiceAge.Adult);
                synthesizer.Rate = 0;
                synthesizer.Volume = 100;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Speech init failed: {ex.Message}");
            }
        }

        private void Speak(string message)
        {
            if (synthesizer != null)
            {
                try
                {
                    synthesizer.SpeakAsyncCancelAll();
                    synthesizer.SpeakAsync(message);
                }
                catch
                {
                    // Fallback silently if speech engine fails
                }
            }
        }

        private void btnSend_Click(object sender, RoutedEventArgs e)
        {
            string userInput = txtUserInput.Text.Trim();
            if (string.IsNullOrWhiteSpace(userInput)) return;

            AppendMessage("You", userInput);
            txtUserInput.Clear();
            ProcessUserInput(userInput);
        }

        private void TxtUserInput_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                btnSend_Click(sender, e);
            }
        }

        private void ProcessUserInput(string userInput)
        {
            // Log interaction to activity log
            dbHelper?.LogActivity($"User input received: \"{userInput}\"");

            // --- CONVERSATIONAL REMINDER STATE CHECK ---
            if (pendingReminderTaskId.HasValue)
            {
                string cleanAnswer = userInput.Trim().ToLower();
                cleanAnswer = Regex.Replace(cleanAnswer, @"[?.,!]$", "").Trim();

                if (cleanAnswer == "no" || cleanAnswer == "no thanks" || cleanAnswer == "no reminder" || cleanAnswer.Contains("don't want") || cleanAnswer.Contains("dont want"))
                {
                    AppendMessage("Bot", $"Task added: '{pendingReminderTaskTitle}' (no reminder set).");
                    dbHelper?.LogActivity($"Task Added: '{pendingReminderTaskTitle}' (no reminder set)");
                    RefreshTaskList();
                    RefreshLogList();
                    pendingReminderTaskId = null;
                    pendingReminderTaskTitle = null;
                    return;
                }

                // Check for a date
                DateTime? parsedDate = null;
                if (cleanAnswer.Contains("tomorrow"))
                {
                    parsedDate = DateTime.Today.AddDays(1).AddHours(9);
                }
                else if (Regex.IsMatch(cleanAnswer, @"\bin (\d+) days?\b"))
                {
                    var match = Regex.Match(cleanAnswer, @"\bin (\d+) days?\b");
                    parsedDate = DateTime.Today.AddDays(int.Parse(match.Groups[1].Value)).AddHours(9);
                }
                else if (Regex.IsMatch(cleanAnswer, @"\bin (\d+) hours?\b"))
                {
                    var match = Regex.Match(cleanAnswer, @"\bin (\d+) hours?\b");
                    parsedDate = DateTime.Now.AddHours(int.Parse(match.Groups[1].Value));
                }
                else if (cleanAnswer.Contains("next week"))
                {
                    parsedDate = DateTime.Today.AddDays(7).AddHours(9);
                }

                if (parsedDate.HasValue)
                {
                    dbHelper?.UpdateTaskReminder(pendingReminderTaskId.Value, parsedDate.Value);
                    string dateExpr = "tomorrow";
                    if (cleanAnswer.Contains("tomorrow")) dateExpr = "tomorrow";
                    else if (cleanAnswer.Contains("days")) dateExpr = $"{parsedDate.Value:yyyy-MM-dd}";
                    else dateExpr = $"{parsedDate.Value:yyyy-MM-dd HH:mm}";

                    AppendMessage("Bot", $"Reminder set for '{pendingReminderTaskTitle}' on {dateExpr}'s date.");
                    RefreshTaskList();
                    RefreshLogList();
                    pendingReminderTaskId = null;
                    pendingReminderTaskTitle = null;
                    return;
                }

                if (cleanAnswer == "yes" || cleanAnswer == "yeah" || cleanAnswer == "sure" || cleanAnswer == "ok" || cleanAnswer == "okay")
                {
                    AppendMessage("Bot", "When would you like the reminder? (e.g., tomorrow, in 3 days)");
                    return;
                }

                // If user typed something else completely (another command or query), reset state and let it fall through
                pendingReminderTaskId = null;
                pendingReminderTaskTitle = null;
            }

            // --- NLP SIMULATION & DIRECT INTENT PARSING ---
            var nlpResult = NlpProcessor.ParseInput(userInput);
            
            if (nlpResult.Intent == NlpIntent.Exit)
            {
                AppendMessage("Bot", "Stay safe online! Goodbye.");
                dbHelper?.LogActivity("Application closed via chat.");
                Close();
                return;
            }
            else if (nlpResult.Intent == NlpIntent.StartQuiz)
            {
                AppendMessage("Bot", "Switching to the Cybersecurity Quiz Game! Let's test your knowledge.");
                SwitchTab("Quiz");
                BtnStartQuiz_Click(null, null);
                return;
            }
            else if (nlpResult.Intent == NlpIntent.ShowLog)
            {
                SwitchTab("Log");
                RefreshLogList();

                var logs = dbHelper?.GetRecentActivityLogs(5);
                string reply = "Here’s a summary of recent actions:";
                if (logs != null && logs.Count > 0)
                {
                    for (int i = 0; i < logs.Count; i++)
                    {
                        string rawDesc = logs[i].Description;
                        string mapped = rawDesc;

                        if (rawDesc.StartsWith("Task Added: '"))
                        {
                            int firstQuote = rawDesc.IndexOf("'");
                            int lastQuote = rawDesc.LastIndexOf("'");
                            if (firstQuote >= 0 && lastQuote > firstQuote)
                            {
                                string title = rawDesc.Substring(firstQuote + 1, lastQuote - firstQuote - 1);
                                if (rawDesc.Contains("Reminder set"))
                                {
                                    string rDate = "tomorrow";
                                    if (rawDesc.Contains("tomorrow")) rDate = "tomorrow";
                                    else if (rawDesc.Contains("for "))
                                    {
                                        int forIdx = rawDesc.IndexOf("for ");
                                        rDate = rawDesc.Substring(forIdx + 4).Trim(')');
                                    }
                                    mapped = $"Reminder set for '{title}' {rDate}.";
                                }
                                else
                                {
                                    mapped = $"Task added: '{title}' (no reminder set).";
                                }
                            }
                        }
                        else if (rawDesc.StartsWith("Reminder set: '"))
                        {
                            int firstQuote = rawDesc.IndexOf("'");
                            int lastQuote = rawDesc.LastIndexOf("'");
                            if (firstQuote >= 0 && lastQuote > firstQuote)
                            {
                                string title = rawDesc.Substring(firstQuote + 1, lastQuote - firstQuote - 1);
                                string timeStr = rawDesc.Substring(lastQuote + 1).Replace("on", "").Trim();
                                if (timeStr.Contains("tomorrow")) timeStr = "tomorrow";
                                mapped = $"Reminder set for '{title}' {timeStr}.";
                            }
                        }
                        else if (rawDesc.StartsWith("Task Deleted: '"))
                        {
                            int firstQuote = rawDesc.IndexOf("'");
                            int lastQuote = rawDesc.LastIndexOf("'");
                            if (firstQuote >= 0 && lastQuote > firstQuote)
                            {
                                string title = rawDesc.Substring(firstQuote + 1, lastQuote - firstQuote - 1);
                                mapped = $"Task deleted: '{title}'.";
                            }
                        }
                        else if (rawDesc.Contains("Quiz started"))
                        {
                            mapped = "Quiz started.";
                        }
                        else if (rawDesc.Contains("Quiz finished"))
                        {
                            mapped = $"Quiz completed - {rawDesc.Substring(rawDesc.IndexOf("Score:")).Trim()}.";
                        }
                        
                        reply += $"\n  {i + 1}. {mapped}";
                    }
                }
                else
                {
                    reply += "\n  No recent actions logged.";
                }

                AppendMessage("Bot", reply);
                return;
            }
            else if (nlpResult.Intent == NlpIntent.ShowTasks)
            {
                AppendMessage("Bot", "Sure, showing your cybersecurity tasks panel.");
                SwitchTab("Tasks");
                return;
            }
            else if (nlpResult.Intent == NlpIntent.Help)
            {
                AppendMessage("Bot", "You can ask me questions about passwords, phishing, and browsing. You can also command me to:\n" +
                                     "- 'Add task - Enable 2FA'\n" +
                                     "- 'Remind me to update passwords tomorrow'\n" +
                                     "- 'Start the quiz'\n" +
                                     "- 'Show activity log'");
                return;
            }
            else if (nlpResult.Intent == NlpIntent.AddTask)
            {
                if (dbHelper != null)
                {
                    int taskId = dbHelper.AddTask(nlpResult.TaskTitle, nlpResult.TaskDescription, nlpResult.ReminderDate);
                    RefreshTaskList();
                    RefreshLogList();

                    if (nlpResult.ReminderDate.HasValue)
                    {
                        string dateExpr = nlpResult.DateExpression ?? "tomorrow";
                        if (dateExpr == "tomorrow") dateExpr = "tomorrow";
                        AppendMessage("Bot", $"Reminder set for '{nlpResult.TaskTitle}' on {dateExpr}'s date.");
                    }
                    else
                    {
                        AppendMessage("Bot", $"Task added: '{nlpResult.TaskTitle}.' Would you like to set a reminder for this task?");
                        pendingReminderTaskId = taskId;
                        pendingReminderTaskTitle = nlpResult.TaskTitle;
                    }
                }
                else
                {
                    AppendMessage("Bot", "Database connection is unavailable. Unable to add task.");
                }
                return;
            }

            // --- TRADITIONAL CHATBOT CHATFLOW FROM PART 2 ---

            // Sentiment detection
            if (userInput.Contains("worried", StringComparison.OrdinalIgnoreCase))
            {
                AppendMessage("Bot", "It's completely understandable to feel that way. Scammers can be very convincing. Let me share a tip to help you stay safe.");
                GiveFollowUp("phishing tip");
                return;
            }
            if (userInput.Contains("frustrated", StringComparison.OrdinalIgnoreCase))
            {
                AppendMessage("Bot", "I hear your frustration. Cybersecurity can feel overwhelming, but small steps make a big difference. Here's something simple you can do:");
                GiveFollowUp("password");
                return;
            }
            if (userInput.Contains("curious", StringComparison.OrdinalIgnoreCase))
            {
                AppendMessage("Bot", "I love your curiosity! Cybersecurity is fascinating. Let me share something interesting:");
                GiveFollowUp("privacy");
                return;
            }

            // Follow-up requests
            if (lastTopic != null &&
                (userInput.Contains("another tip", StringComparison.OrdinalIgnoreCase) ||
                 userInput.Contains("explain more", StringComparison.OrdinalIgnoreCase) ||
                 userInput.Contains("tell me more", StringComparison.OrdinalIgnoreCase)))
            {
                GiveFollowUp(lastTopic);
                return;
            }

            // Detect and save name
            if (userInput.StartsWith("my name is", StringComparison.OrdinalIgnoreCase))
            {
                userName = userInput.Substring(10).Trim();
                lblUserWelcome.Text = $"User: {userName}";
                AppendMessage("Bot", $"Nice to meet you, {userName}! I'll remember your name.");
                dbHelper?.LogActivity($"User name updated in memory: {userName}");
                return;
            }

            // Detect and save favourite topic
            if (userInput.StartsWith("i'm interested in", StringComparison.OrdinalIgnoreCase) ||
                userInput.StartsWith("i like", StringComparison.OrdinalIgnoreCase))
            {
                topic = userInput.Replace("i'm interested in", "", StringComparison.OrdinalIgnoreCase)
                                 .Replace("i like", "", StringComparison.OrdinalIgnoreCase)
                                 .Trim();
                lastTopic = topic;
                AppendMessage("Bot", $"Great! I'll remember that you're interested in {topic}. It's a crucial part of staying safe online.");
                dbHelper?.LogActivity($"User interest saved: {topic}");
                return;
            }

            // Personalized recall
            if (topic != null && userInput.Contains("tip", StringComparison.OrdinalIgnoreCase))
            {
                AppendMessage("Bot", $"As someone interested in {topic}, you might want to review the security settings on your accounts.");
                return;
            }
            if (userName != "User" && userInput.Contains("hello", StringComparison.OrdinalIgnoreCase))
            {
                AppendMessage("Bot", $"Hello again, {userName}! Ready for more cybersecurity tips?");
                return;
            }

            // Random response topics
            foreach (var topicKey in randomResponses.Keys)
            {
                if (userInput.IndexOf(topicKey, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    lastTopic = topicKey;
                    var responses = randomResponses[topicKey];
                    Random rand = new Random();
                    string selected = responses[rand.Next(responses.Count)];
                    AppendMessage("Bot", selected);
                    return;
                }
            }

            // Keyword recognition
            foreach (var keyword in qaDictionary.Keys)
            {
                if (userInput.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    lastTopic = keyword;
                    AppendMessage("Bot", qaDictionary[keyword]);
                    return;
                }
            }

            // Fallback
            AppendMessage("Bot", "I didn’t quite understand that. Could you rephrase?");
        }

        private void GiveFollowUp(string topic)
        {
            // Random responses
            if (randomResponses.ContainsKey(topic))
            {
                var responses = randomResponses[topic];
                Random random = new Random();
                string randomResponse = responses[random.Next(responses.Count)];
                AppendMessage("Bot", randomResponse);
                return;
            }

            // Keyword responses
            if (qaDictionary.ContainsKey(topic))
            {
                AppendMessage("Bot", $"Here’s more detail on {topic}: {qaDictionary[topic]}");
                return;
            }

            // (extra tips)
            if (topic.Equals("phishing", StringComparison.OrdinalIgnoreCase))
            {
                if (randomResponses.ContainsKey("phishing tip"))
                {
                    var tips = randomResponses["phishing tip"];
                    Random random = new Random();
                    string randomTip = tips[random.Next(tips.Count)];
                    AppendMessage("Bot", randomTip);
                    return;
                }
            }
            AppendMessage("Bot", "I don’t have more information on that topic right now, but feel free to ask about something else!");
        }

        private void InitializeBot()
        {
            qaDictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "how are you?", "I'm functioning securely and ready to help you stay safe online!" },
                { "what's your purpose?", "My purpose is to raise awareness about cybersecurity and help you protect yourself from online threats." },
                { "what can i ask you about?", "You can ask me about password safety, phishing scams, and safe browsing practices." },
                { "what is password safety?", "Use long, unique passwords with a mix of letters, numbers, and symbols. Consider a password manager." },
                { "what is phishing?", "Phishing emails often pretend to be from trusted sources. Always check the sender’s address and avoid clicking suspicious links." },
                { "safe browsing", "Keep your browser updated, avoid downloading from unknown sites, and use HTTPS websites whenever possible." },
                { "password", "Make sure to use strong, unique passwords for each account. Avoid using personal details in your passwords." },
                { "scam", "Watch out for scams! Never share personal information with unknown sources, and verify suspicious messages." },
                { "privacy", "Protect your privacy by limiting what you share online, using secure connections and checking app permissions." },
                { "what is two-factor authentication?", "It’s an extra layer of security requiring a second form of verification, like a code on your phone." },
                { "what is ransomware?", "Ransomware locks your files until you pay a ransom. Always back up your data." },
                { "what is malware?", "Malware is software designed to harm your computer, steal data, or spy on you." },
                { "what is a vpn?", "A VPN encrypts your internet traffic and hides your IP address, improving privacy and security." },
                { "what is social engineering?", "It’s manipulating people into revealing confidential information. Always verify requests before acting." },
                { "what is a firewall?", "A firewall blocks unauthorized access to your computer or network while allowing safe traffic." },
                { "what is spyware?", "Spyware secretly monitors your activity and collects personal information without your consent." },
                { "what is adware?", "Adware shows unwanted ads and can slow down your computer. Avoid suspicious downloads." },
                { "what is identity theft?", "Identity theft is when someone steals your personal information to commit fraud." },
                { "what is encryption?", "Encryption scrambles data so only authorized parties can read it." },
                { "what is a ddos attack?", "A Distributed Denial of Service attack floods a server with traffic to make it unavailable." },
                { "what is a trojan horse?", "A Trojan disguises itself as legitimate software but contains harmful code." },
                { "what is a worm?", "A worm is malware that spreads itself across networks without user action." },
                { "what is spear phishing?", "Spear phishing targets specific individuals with personalized fake emails." },
                { "what is whaling?", "Whaling is phishing aimed at high-profile targets like executives." },
                { "what is a botnet?", "A botnet is a network of infected computers controlled by hackers." },
                { "what is brute force attack?", "It’s trying many password combinations until the correct one is found." },
                { "what is keylogging?", "Keyloggers record your keystrokes to steal passwords and sensitive data." },
                { "what is patching?", "Patching means updating software to fix security vulnerabilities." },
                { "what is zero-day exploit?", "It’s an attack that exploits a software flaw before developers can fix it." },
                { "what is cyber hygiene?", "Cyber hygiene means practicing safe habits like updating software and using strong passwords." },
                { "what is multi-factor authentication?", "It requires two or more verification methods, like a password and fingerprint." },
                { "what is a digital certificate?", "It verifies the authenticity of websites and encrypts communication." },
                { "what is spam?", "Spam is unwanted, often malicious, email sent in bulk." },
                { "what is a security breach?", "It’s when unauthorized people gain access to protected data." },
                { "what is cyberbullying?", "Cyberbullying is harassment or intimidation using digital platforms." },
                { "what is insider threat?", "It’s when someone within an organization misuses access to harm the company." },
                { "what is cloud security?", "Cloud security protects data stored online from breaches and leaks." },
                { "what is a digital footprint?", "Your digital footprint is the trail of data you leave online." },
                { "what is password manager?", "A password manager stores and encrypts your passwords securely." },
                { "what is cybercrime?", "Cybercrime includes hacking, fraud, identity theft, and other online illegal activities." },
                { "what is phishing sms?", "Phishing SMS, or smishing, tricks you into clicking malicious links via text messages." },
                { "what is phishing call?", "Phishing calls, or vishing, use phone calls to trick you into giving personal info." },
                { "what is phishing website?", "A phishing website mimics a real site to steal login credentials." },
                { "what is phishing campaign?", "A phishing campaign is a coordinated attempt to trick many users." },
                { "what is phishing test?", "A phishing test simulates attacks to train employees." },
                { "what is phishing report?", "Reporting phishing helps authorities and companies block attacks." },
                { "what is phishing example?", "An example is an email pretending to be your bank asking for login details." },
                { "what is cyber awareness?", "Cyber awareness means understanding online risks and practicing safe behaviors." },
                { "what is phishing scam?", "It’s a fraudulent attempt to steal sensitive information via fake messages." }
            };
        }

        private readonly string asciiBanner = @"
              .--------.
             / .------. \
            / /        \ \
            | |        | |
            | |  LOCK  | |
            | |        | |
            \ \        / /
             \ '------' /
              '--------'
        [ CYBERSECURITY AWARENESS BOT ]
        ";

        private Dictionary<string, List<string>> randomResponses = new(StringComparer.OrdinalIgnoreCase)
        {
            { "phishing tip", new List<string>
            {
                "Be cautious of emails asking for personal information. Scammers often disguise themselves as trusted organisations.",
                "Always check the sender's email carefully. Phishing emails often have misspelled addresses or unusual domains.",
                "Never click on suspicious links or attachments. Hover over the links until you see the actual URL, and if it looks suspicious, don't click it."
            }
            }
        };

        // ==========================================
        // Tab Navigation Logic
        // ==========================================
        private void BtnNav_Click(object sender, RoutedEventArgs e)
        {
            Button clicked = (Button)sender;
            string tab = clicked.Tag.ToString();
            SwitchTab(tab);
        }

        private void SwitchTab(string tabName)
        {
            // Reset nav button styling
            btnNavChat.Style = (Style)FindResource("SidebarButton");
            btnNavTasks.Style = (Style)FindResource("SidebarButton");
            btnNavQuiz.Style = (Style)FindResource("SidebarButton");
            btnNavLog.Style = (Style)FindResource("SidebarButton");

            // Hide all views
            viewChat.Visibility = Visibility.Collapsed;
            viewTasks.Visibility = Visibility.Collapsed;
            viewQuiz.Visibility = Visibility.Collapsed;
            viewLog.Visibility = Visibility.Collapsed;

            // Highlight selected and show view
            switch (tabName)
            {
                case "Chat":
                    btnNavChat.Style = (Style)FindResource("SidebarButtonActive");
                    viewChat.Visibility = Visibility.Visible;
                    break;
                case "Tasks":
                    btnNavTasks.Style = (Style)FindResource("SidebarButtonActive");
                    viewTasks.Visibility = Visibility.Visible;
                    RefreshTaskList();
                    break;
                case "Quiz":
                    btnNavQuiz.Style = (Style)FindResource("SidebarButtonActive");
                    viewQuiz.Visibility = Visibility.Visible;
                    break;
                case "Log":
                    btnNavLog.Style = (Style)FindResource("SidebarButtonActive");
                    viewLog.Visibility = Visibility.Visible;
                    RefreshLogList();
                    break;
            }
        }

        // ==========================================
        // Task Assistant Logic
        // ==========================================
        private void RefreshTaskList()
        {
            if (dbHelper != null && lvTasks != null)
            {
                try
                {
                    var tasks = dbHelper.GetAllTasks();
                    lvTasks.ItemsSource = tasks;
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Failed to load tasks: {ex.Message}");
                }
            }
        }

        private void BtnAddTask_Click(object sender, RoutedEventArgs e)
        {
            string title = txtNewTaskTitle.Text.Trim();
            string desc = txtNewTaskDesc.Text.Trim();
            
            if (string.IsNullOrWhiteSpace(title))
            {
                MessageBox.Show("Please enter a task title.", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            DateTime? reminderDate = null;
            string selectedTime = ((ComboBoxItem)cmbReminderTime.SelectedItem)?.Content.ToString();
            switch (selectedTime)
            {
                case "Tomorrow":
                    reminderDate = DateTime.Today.AddDays(1).AddHours(9);
                    break;
                case "In 3 days":
                    reminderDate = DateTime.Today.AddDays(3).AddHours(9);
                    break;
                case "In 7 days":
                    reminderDate = DateTime.Today.AddDays(7).AddHours(9);
                    break;
                case "In 14 days":
                    reminderDate = DateTime.Today.AddDays(14).AddHours(9);
                    break;
            }

            if (dbHelper != null)
            {
                dbHelper.AddTask(title, desc, reminderDate);
                
                txtNewTaskTitle.Clear();
                txtNewTaskDesc.Clear();
                cmbReminderTime.SelectedIndex = 0;

                RefreshTaskList();
                RefreshLogList();
            }
        }

        private void BtnDeleteTask_Click(object sender, RoutedEventArgs e)
        {
            if (lvTasks.SelectedItem is CybersecurityTask selectedTask)
            {
                if (dbHelper != null)
                {
                    dbHelper.DeleteTask(selectedTask.Id);
                    RefreshTaskList();
                    RefreshLogList();
                }
            }
            else
            {
                MessageBox.Show("Please select a task to delete.", "Select Task", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void TaskCheckBox_Changed(object sender, RoutedEventArgs e)
        {
            if (sender is CheckBox cb && cb.Tag is int id && dbHelper != null)
            {
                bool isChecked = cb.IsChecked ?? false;
                dbHelper.ToggleTaskCompleted(id, isChecked);
                RefreshTaskList();
                RefreshLogList();
            }
        }

        private void LvTasks_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            // Optional selection handling
        }

        // ==========================================
        // Quiz Mini-Game Logic
        // ==========================================
        private bool isQuizAnsweringState = true; // True = submit answer state, False = next question state

        private void BtnStartQuiz_Click(object sender, RoutedEventArgs e)
        {
            quizEngine.Reset();
            
            quizStartView.Visibility = Visibility.Collapsed;
            quizFinishedView.Visibility = Visibility.Collapsed;
            quizQuestionView.Visibility = Visibility.Visible;

            dbHelper?.LogActivity("Cybersecurity Quiz started.");
            ShowNextQuestion();
        }

        private void ShowNextQuestion()
        {
            var q = quizEngine.GetCurrentQuestion();
            if (q == null)
            {
                ShowQuizResults();
                return;
            }

            isQuizAnsweringState = true;
            btnQuizAction.Content = "Submit Answer";
            btnQuizAction.Background = (Brush)new BrushConverter().ConvertFrom("#0E639C");
            lblQuizFeedback.Text = "";
            lblQuizFeedback.Foreground = Brushes.White;

            lblQuizProgress.Text = $"Question {quizEngine.GetCurrentQuestionNumber()} of {quizEngine.GetTotalQuestionsCount()}";
            lblQuizScore.Text = $"Score: {quizEngine.GetScore()}/{quizEngine.GetTotalQuestionsCount()}";
            lblQuestionText.Text = q.Text;

            lbQuizOptions.ItemsSource = q.Options;
            lbQuizOptions.SelectedIndex = -1;
            lbQuizOptions.IsEnabled = true;
        }

        private void BtnQuizAction_Click(object sender, RoutedEventArgs e)
        {
            if (isQuizAnsweringState)
            {
                // Answering state: validate selection and submit
                int selectedIndex = lbQuizOptions.SelectedIndex;
                if (selectedIndex == -1)
                {
                    MessageBox.Show("Please select an answer first.", "Select Answer", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                lbQuizOptions.IsEnabled = false;

                string feedback;
                bool isCorrect;
                quizEngine.SubmitAnswer(selectedIndex, out feedback, out isCorrect);

                lblQuizFeedback.Text = feedback;
                lblQuizFeedback.Foreground = isCorrect ? Brushes.LightGreen : Brushes.OrangeRed;
                
                Speak(feedback);

                isQuizAnsweringState = false;
                btnQuizAction.Content = "Next Question";
                btnQuizAction.Background = (Brush)new BrushConverter().ConvertFrom("#30D158");
                btnQuizAction.Foreground = Brushes.Black;
                
                lblQuizScore.Text = $"Score: {quizEngine.GetScore()}/{quizEngine.GetTotalQuestionsCount()}";
            }
            else
            {
                // Next question state
                if (quizEngine.HasMoreQuestions())
                {
                    ShowNextQuestion();
                }
                else
                {
                    ShowQuizResults();
                }
            }
        }

        private void ShowQuizResults()
        {
            quizQuestionView.Visibility = Visibility.Collapsed;
            quizFinishedView.Visibility = Visibility.Visible;

            lblQuizFinalScore.Text = $"Final Score: {quizEngine.GetScore()} / {quizEngine.GetTotalQuestionsCount()}";
            lblQuizFinalFeedback.Text = quizEngine.GetFinalFeedback();

            string speakResults = $"Quiz complete. You scored {quizEngine.GetScore()} out of {quizEngine.GetTotalQuestionsCount()}. {quizEngine.GetFinalFeedback()}";
            Speak(speakResults);

            dbHelper?.LogActivity($"Cybersecurity Quiz finished. Score: {quizEngine.GetScore()}/{quizEngine.GetTotalQuestionsCount()}");
            RefreshLogList();
        }

        // ==========================================
        // Activity Log Logic
        // ==========================================
        private void RefreshLogList()
        {
            if (dbHelper != null && lvActivityLog != null)
            {
                try
                {
                    int limit = 10;
                    if (cmbLogLimit != null && cmbLogLimit.SelectedItem is ComboBoxItem item)
                    {
                        string val = item.Content.ToString();
                        if (val == "Last 5") limit = 5;
                        else if (val == "Last 10") limit = 10;
                        else if (val == "Last 25") limit = 25;
                        else if (val == "All Logs") limit = 500;
                    }

                    var logs = dbHelper.GetRecentActivityLogs(limit);
                    lvActivityLog.ItemsSource = logs;
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Failed to load logs: {ex.Message}");
                }
            }
        }

        private void BtnRefreshLog_Click(object sender, RoutedEventArgs e)
        {
            RefreshLogList();
        }

        private void CmbLogLimit_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            RefreshLogList();
        }
    }
}