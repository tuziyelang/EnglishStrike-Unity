using System;
using UnityEngine;

namespace EnglishStrike
{
    [Serializable]
    public sealed class Grade3Lesson
    {
        public int patrol;
        public string theme, chinese;
        public Phrase[] words, expressions;
        public Phrase exchange;

        public int ItemCount => words.Length + expressions.Length + 1;
        public Phrase Item(int index)
        {
            if (index < words.Length) return words[index];
            index -= words.Length;
            return index < expressions.Length ? expressions[index] : exchange;
        }
    }

    [Serializable]
    public sealed class Grade3Deck
    {
        public Grade3Lesson[] lessons;

        public static Grade3Deck Load()
        {
            var asset = Resources.Load<TextAsset>("grade3-wuhan");
            return asset ? JsonUtility.FromJson<Grade3Deck>(asset.text) : null;
        }

        public Grade3Lesson ForPatrol(int patrol) => Array.Find(lessons, lesson => lesson.patrol == patrol);
        public static AudioClip LoadAudio(Phrase phrase) =>
            Resources.Load<AudioClip>(System.IO.Path.ChangeExtension(phrase.audioPath, null));
    }
}
