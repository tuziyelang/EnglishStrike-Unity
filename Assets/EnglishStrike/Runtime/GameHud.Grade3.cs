using System;
using UnityEngine;
using UnityEngine.UI;

namespace EnglishStrike
{
    public sealed partial class GameHud
    {
        Font grade3Font;
        RectTransform grade3Book;
        Text grade3Title;
        Text[] englishItems, chineseItems;
        Button[] lessonTabs;
        Grade3Lesson selectedLesson;

        void BuildGrade3MenuButton(string title, Transform parent, float left, float right, Action click)
        {
            if (!grade3Font) grade3Font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "SimHei" }, 24);
            var button = Button(title, parent, left, .58f, right, .638f, click);
            if (grade3Font) button.GetComponentInChildren<Text>().font = grade3Font;
        }

        public bool Grade3BookVisible => grade3Book && grade3Book.gameObject.activeInHierarchy;
        public bool PlayGrade3Item(int index) => Grade3BookVisible && index >= 0 && index < selectedLesson.ItemCount &&
            session.routeVocabulary.PlayStudyItem(selectedLesson.Item(index));

        public void ShowGrade3Book()
        {
            if (session.Grade3 == null || !session.routeVocabulary || playerHealth.Dead) return;
            if (!session.Paused) session.TogglePause("grade3-book");
            if (!grade3Book) BuildGrade3Book();
            menu.gameObject.SetActive(false);
            grade3Book.gameObject.SetActive(true);
            SelectGrade3Lesson(selectedLesson ?? session.Grade3.lessons[0]);
        }

        public void CloseGrade3Book()
        {
            if (!Grade3BookVisible) return;
            session.routeVocabulary.StopStudyAudio();
            grade3Book.gameObject.SetActive(false);
        }

        void BuildGrade3Book()
        {
            grade3Book = Panel("Grade 3 English", safe, Vector2.zero, Vector2.one, new Color(.023f, .032f, .035f, .93f));
            var page = Panel("Lesson", grade3Book, new Vector2(.075f, .08f), new Vector2(.925f, .92f),
                new Color(.075f, .105f, .111f, 1));
            BookLabel("Title", page, .05f, .861f, .73f, .96f, 40, "三年级英语 · 词汇本", true);
            var back = Button("返回游戏", page, .80f, .89f, .95f, .96f, session.Continue);
            if (grade3Font) back.GetComponentInChildren<Text>().font = grade3Font;
            var lessons = session.Grade3.lessons;
            lessonTabs = new Button[lessons.Length];
            float tabWidth = .90f / lessons.Length;
            for (int i = 0; i < lessons.Length; i++)
            {
                var lesson = lessons[i];
                float left = .05f + tabWidth * i;
                var tab = Button(lesson.chinese, page, left, .78f, left + tabWidth - .009f, .848f, () => SelectGrade3Lesson(lesson));
                if (grade3Font) tab.GetComponentInChildren<Text>().font = grade3Font;
                lessonTabs[i] = tab;
            }
            grade3Title = BookLabel("Theme", page, .06f, .698f, .95f, .77f, 27, "", false);
            grade3Title.color = new Color(.96f, .82f, .54f);
            int count = lessons[0].ItemCount;
            englishItems = new Text[count];
            chineseItems = new Text[count];
            for (int i = 0; i < count; i++)
            {
                float top = .686f - i * .084f;
                float bottom = i == count - 1 ? .064f : top - .074f;
                var row = Panel("Study item", page, new Vector2(.05f, bottom), new Vector2(.95f, top),
                    new Color(.11f, .15f, .155f));
                englishItems[i] = BookLabel("English", row, .027f, 0, .52f, 1, 28, "", false);
                chineseItems[i] = BookLabel("Chinese", row, .54f, 0, .85f, 1, 24, "", true);
                int item = i;
                var listen = Button("播放", row, .87f, .12f, .978f, .88f, () => PlayGrade3Item(item));
                if (grade3Font) listen.GetComponentInChildren<Text>().font = grade3Font;
            }
        }

        void SelectGrade3Lesson(Grade3Lesson lesson)
        {
            if (selectedLesson != lesson) session.routeVocabulary.StopStudyAudio();
            selectedLesson = lesson;
            grade3Title.text = lesson.theme;
            for (int i = 0; i < lessonTabs.Length; i++)
                lessonTabs[i].GetComponent<Image>().color = session.Grade3.lessons[i] == lesson ?
                    new Color(.22f, .35f, .33f) : new Color(.12f, .14f, .15f);
            for (int i = 0; i < englishItems.Length; i++)
            {
                var phrase = lesson.Item(i);
                englishItems[i].text = phrase.english;
                chineseItems[i].text = phrase.chinese;
            }
        }

        Text BookLabel(string name, Transform host, float left, float bottom, float right, float top, int size, string value, bool chinese)
        {
            var label = Label(name, host, new Vector2(left, bottom), new Vector2(right, top), size, TextAnchor.MiddleLeft);
            if (chinese && grade3Font) label.font = grade3Font;
            label.text = value;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 18;
            label.resizeTextMaxSize = size;
            return label;
        }
    }
}
