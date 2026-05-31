using System.Collections.Generic;
using System.Text.RegularExpressions;

public static class PromptSoalParser
{
    private enum SectionType
    {
        None,
        KartuSoal,
        KartuNkri
    }

    public static bool TryParse(
        string markdown,
        out List<SoalQuestion> soalQuestions,
        out List<NKRIQuestion> nkriQuestions)
    {
        soalQuestions = new List<SoalQuestion>();
        nkriQuestions = new List<NKRIQuestion>();

        if (string.IsNullOrWhiteSpace(markdown))
        {
            return false;
        }

        string[] lines = markdown.Split('\n');
        SectionType section = SectionType.None;

        ParsedSoal currentSoal = null;
        bool waitingQuestionLine = false;

        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            if (string.IsNullOrEmpty(line))
            {
                continue;
            }

            if (line.StartsWith("# Kartu Soal"))
            {
                if (currentSoal != null)
                {
                    AddParsedSoal(currentSoal, soalQuestions);
                    currentSoal = null;
                }
                section = SectionType.KartuSoal;
                waitingQuestionLine = false;
                continue;
            }

            if (line.StartsWith("# Kartu NKRI"))
            {
                if (currentSoal != null)
                {
                    AddParsedSoal(currentSoal, soalQuestions);
                    currentSoal = null;
                }
                section = SectionType.KartuNkri;
                waitingQuestionLine = false;
                continue;
            }

            if (section == SectionType.KartuSoal)
            {
                if (line.StartsWith("### "))
                {
                    if (currentSoal != null)
                    {
                        AddParsedSoal(currentSoal, soalQuestions);
                    }

                    currentSoal = new ParsedSoal();
                    waitingQuestionLine = true;
                    continue;
                }

                if (waitingQuestionLine)
                {
                    if (line.StartsWith("---"))
                    {
                        continue;
                    }

                    currentSoal.Question = line;
                    waitingQuestionLine = false;
                    continue;
                }

                if (currentSoal == null)
                {
                    continue;
                }

                if (TryReadOption(line, out int optionIndex, out string optionText))
                {
                    currentSoal.Options[optionIndex] = optionText;
                    continue;
                }

                if (line.StartsWith("**Kunci:**"))
                {
                    string key = line.Replace("**Kunci:**", "").Trim().ToLower();
                    currentSoal.CorrectIndex = KeyToIndex(key);
                    continue;
                }

                if (!line.StartsWith("---") && string.IsNullOrEmpty(currentSoal.Question))
                {
                    currentSoal.Question = line;
                }

                continue;
            }

            if (section == SectionType.KartuNkri)
            {
                Match nkriMatch = Regex.Match(line, @"^\d+\.\s*(.+)$");
                if (!nkriMatch.Success)
                {
                    continue;
                }

                string question = nkriMatch.Groups[1].Value.Trim();
                if (!string.IsNullOrEmpty(question))
                {
                    nkriQuestions.Add(new NKRIQuestion { question = question });
                }
            }
        }

        if (currentSoal != null)
        {
            AddParsedSoal(currentSoal, soalQuestions);
        }

        return soalQuestions.Count > 0 || nkriQuestions.Count > 0;
    }

    private static bool TryReadOption(string line, out int index, out string optionText)
    {
        index = -1;
        optionText = string.Empty;

        Match optionMatch = Regex.Match(line, @"^([a-dA-D])\.\s*(.+)$");
        if (!optionMatch.Success)
        {
            return false;
        }

        index = KeyToIndex(optionMatch.Groups[1].Value.ToLower());
        optionText = optionMatch.Groups[2].Value.Trim();
        return index >= 0;
    }

    private static int KeyToIndex(string key)
    {
        switch (key)
        {
            case "a": return 0;
            case "b": return 1;
            case "c": return 2;
            case "d": return 3;
            default: return -1;
        }
    }

    private static void AddParsedSoal(ParsedSoal parsed, List<SoalQuestion> target)
    {
        if (parsed == null || string.IsNullOrEmpty(parsed.Question))
        {
            return;
        }

        SoalQuestion soalQuestion = new SoalQuestion
        {
            question = parsed.Question,
            correctIndex = parsed.CorrectIndex
        };

        for (int i = 0; i < 4; i++)
        {
            soalQuestion.options.Add(new QuestionOption { text = parsed.Options[i] ?? string.Empty });
        }

        if (soalQuestion.correctIndex < 0 || soalQuestion.correctIndex > 3)
        {
            soalQuestion.correctIndex = 0;
        }

        target.Add(soalQuestion);
    }

    private class ParsedSoal
    {
        public string Question;
        public readonly string[] Options = new string[4];
        public int CorrectIndex = -1;
    }
}