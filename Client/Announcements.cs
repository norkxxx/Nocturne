using BepInEx.Configuration;
using UnityEngine;
using IOPath = System.IO.Path;
namespace Nocturne
{
    public partial class Plugin
    {
        string Media(string file) => IOPath.Combine(IOPath.GetDirectoryName(Info.Location), "Assets", file);
        void Configure()
        {
            const string section = "NOC";
            squad = Config.Bind(section, "Squad", true, "Включить отряд. Отключение отменяет будущий выход. Активная группа и перекрытие сохраняются до конца боя.");
            revenge = Config.Bind(section, "Sweep", true, "Зачистка после четырёх личных убийств NOC.");
            announcement = Config.Bind(section, "PA", true, "Три гудка и объявление N.O.C. Без субтитров.");
            chance = Config.Bind(section, "Spawn chance", 100f, new ConfigDescription("Процент обычных рейдов с N.O.C. На рейды мести не влияет.", new AcceptableValueRange<float>(0, 100)));
            lockExits = Config.Bind(section, "Lock exits", true, "Оставить один выход и переходы до гибели группы.");
            regroup = Config.Bind(section, "Regroup", true, "Бойцы вне боя подтягиваются к старшему.");
            spatial = Config.Bind(section, "PA spatial", true, "Пространственное отражение от громкоговорителя.");
            early = Config.Bind(section, "Sweep earliest", 300, new ConfigDescription("Секунды от начала", new AcceptableValueRange<int>(10, 3600)));
            late = Config.Bind(section, "Sweep latest", 480, new ConfigDescription("Секунды от начала", new AcceptableValueRange<int>(10, 3600)));
            lead = Config.Bind(section, "Warning lead", 12f, new ConfigDescription("Сколько секунд до выхода", new AcceptableValueRange<float>(2, 90)));
            loudness = Config.Bind(section, "PA volume", .65f, new ConfigDescription("Громкость", new AcceptableValueRange<float>(0, 1)));
            foreach (var pair in Operation.Normal)
                times[pair.Key] = Config.Bind("NOC minutes", pair.Key, (float)pair.Value, new ConfigDescription("С начала рейда. Ноль отключает обычный выход.", new AcceptableValueRange<float>(0, 180)));
            pa = CreateSpeaker();
            Guard(RestoreAnnouncements);
            var speaker = new GameObject("NOC / PA reflection");
            speaker.transform.SetParent(transform, false);
            horn = speaker.AddComponent<AudioSource>();
            horn.playOnAwake = false;
            horn.priority = 48;
            horn.spatialBlend = 1;
            horn.dopplerLevel = 0;
            horn.minDistance = 40;
            horn.maxDistance = 2000;
            horn.rolloffMode = AudioRolloffMode.Linear;
            speaker.AddComponent<AudioHighPassFilter>().cutoffFrequency = 320;
            speaker.AddComponent<AudioLowPassFilter>().cutoffFrequency = 3900;
        }
    }
}
