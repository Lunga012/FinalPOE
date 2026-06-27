using System;
using System.Collections.Generic;

namespace CybersecurityBot
{
    public class QuizEngine
    {
        private List<Question> questions;
        private int currentQuestionIndex = 0;
        private int score = 0;

        public QuizEngine()
        {
            InitializeQuestions();
        }

        private void InitializeQuestions()
        {
            questions = new List<Question>
            {
                new Question(
                    "What should you do if you receive an email from your bank asking you to log in via a link to verify your password?",
                    new List<string> { "Click the link and log in", "Ignore it", "Report the email as phishing and delete it", "Reply with your login details" },
                    2,
                    "Banks will never ask for your passwords or sensitive details via email. Reporting phishing helps prevent further scams."
                ),
                new Question(
                    "Which of the following describes a strong password?",
                    new List<string> { "Your birthdate followed by your name", "A mix of letters, numbers, symbols, and at least 12 characters", "A word from the dictionary like 'Password123'", "Your pet's name" },
                    1,
                    "Strong passwords should be long and use a complex mix of characters to prevent brute force attacks."
                ),
                new Question(
                    "HTTPS in a website URL indicates that the connection is encrypted and secure.",
                    new List<string> { "True", "False" },
                    0,
                    "HTTPS encrypts the communication between your browser and the website, preventing snooping."
                ),
                new Question(
                    "What is ransomware?",
                    new List<string> { "An advertisement that pop-ups constantly", "Malware that encrypts your files and demands payment to unlock them", "A system update that fixes security vulnerabilities", "A tool to track hacker IPs" },
                    1,
                    "Ransomware locks files until a ransom is paid. Regular backups are the best defense against it."
                ),
                new Question(
                    "It is perfectly safe to use the same strong password across all your accounts.",
                    new List<string> { "True", "False" },
                    1,
                    "If one account gets breached, hackers will try that password on all your other accounts. Always use unique passwords."
                ),
                new Question(
                    "What is two-factor authentication (2FA)?",
                    new List<string> { "Typing your password twice", "An extra layer of security requiring a second form of verification, like a code on your phone", "Using two passwords on the same account", "Logging in on two devices at the same time" },
                    1,
                    "2FA dramatically improves security by requiring a code from your phone or authenticator app in addition to your password."
                ),
                new Question(
                    "What is social engineering?",
                    new List<string> { "A programming method for social media sites", "Manipulating people into revealing confidential or sensitive information", "Building computers in a laboratory", "A style of network security architecture" },
                    1,
                    "Social engineering exploits human psychology rather than technical flaws to steal information."
                ),
                new Question(
                    "A firewall blocks unauthorized access to your computer or network while allowing safe traffic.",
                    new List<string> { "True", "False" },
                    0,
                    "Firewalls act as a gatekeeper to monitor and filter incoming and outgoing network traffic."
                ),
                new Question(
                    "Phishing scams can only happen through emails.",
                    new List<string> { "True", "False" },
                    1,
                    "Phishing can happen via SMS (smishing), phone calls (vishing), and fake websites."
                ),
                new Question(
                    "What is a password manager?",
                    new List<string> { "A spreadsheet where you write down passwords", "An application that stores and encrypts your passwords securely", "A website that tells you if your password is hacked", "A settings panel in Windows" },
                    1,
                    "Password managers securely store, encrypt, and generate strong, unique passwords for all your accounts."
                ),
                new Question(
                    "What is a Zero-Day Exploit?",
                    new List<string> { "An exploit that takes zero days to create", "An attack that targets a software flaw before developers are aware of it or can fix it", "A virus that deletes itself in 24 hours", "An old hacking tool from the year 2000" },
                    1,
                    "Zero-day refers to the fact that developers have had 'zero days' to fix the newly discovered security flaw."
                )
            };
        }

        public void Reset()
        {
            currentQuestionIndex = 0;
            score = 0;
            // Shuffle questions to make it engaging
            ShuffleQuestions();
        }

        private void ShuffleQuestions()
        {
            Random rng = new Random();
            int n = questions.Count;
            while (n > 1)
            {
                n--;
                int k = rng.Next(n + 1);
                Question value = questions[k];
                questions[k] = questions[n];
                questions[n] = value;
            }
        }

        public bool HasMoreQuestions()
        {
            return currentQuestionIndex < questions.Count;
        }

        public Question GetCurrentQuestion()
        {
            if (HasMoreQuestions())
            {
                return questions[currentQuestionIndex];
            }
            return null;
        }

        public int GetCurrentQuestionNumber()
        {
            return currentQuestionIndex + 1;
        }

        public int GetTotalQuestionsCount()
        {
            return questions.Count;
        }

        public bool SubmitAnswer(int answerIndex, out string feedback, out bool isCorrect)
        {
            var q = GetCurrentQuestion();
            if (q == null)
            {
                feedback = "No active question.";
                isCorrect = false;
                return false;
            }

            isCorrect = (answerIndex == q.CorrectIndex);
            if (isCorrect)
            {
                score++;
                feedback = $"Correct! {q.Explanation}";
            }
            else
            {
                feedback = $"Incorrect. The correct answer was: {q.Options[q.CorrectIndex]}. {q.Explanation}";
            }

            currentQuestionIndex++;
            return true;
        }

        public int GetScore() => score;

        public string GetFinalFeedback()
        {
            double percentage = (double)score / questions.Count * 100;
            if (percentage >= 80)
            {
                return $"Great job! You scored {score}/{questions.Count} ({percentage:0}%). You’re a cybersecurity pro!";
            }
            else if (percentage >= 50)
            {
                return $"Good effort! You scored {score}/{questions.Count} ({percentage:0}%). Keep learning to stay safe online!";
            }
            else
            {
                return $"You scored {score}/{questions.Count} ({percentage:0}%). Review the tips and try again to improve your cyber hygiene!";
            }
        }
    }

    public class Question
    {
        public string Text { get; set; }
        public List<string> Options { get; set; }
        public int CorrectIndex { get; set; }
        public string Explanation { get; set; }

        public Question(string text, List<string> options, int correctIndex, string explanation)
        {
            Text = text;
            Options = options;
            CorrectIndex = correctIndex;
            Explanation = explanation;
        }
    }
}
