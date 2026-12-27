using System;
namespace Nocturne
{
    internal static class Archive
    {
        static readonly (string ru, string en)[] Plates ={
        ("На внутренней стороне грудного щита проступает сетка из сот. Под нагрузкой темнеет только разбитая ячейка.","A honeycomb shows through the chest plate. Only the fractured cell goes dark under load."),
        ("Три подвижных сегмента повторяют изгиб спины. Между ними видны дорожки оптического датчика.","Three floating segments follow the spine. Optical traces run through the gaps."),
        ("Под левым краем прячется гибкий стык. Когда владелец наклоняется, край плиты уходит под нагрудную секцию.","A flexible joint tucks the left flank under the chest section when the wearer leans."),
        ("По правому борту идёт тонкая полоса памяти формы. Снятая секция медленно возвращается к заводскому изгибу.","A shape-memory strip draws the right panel back to its original curve after removal."),
        ("Кольцо из керамических чешуек расходится при повороте головы. На просвет между ними нет ни одной прямой щели.","Overlapping ceramic scales part as the head turns. No straight seam runs through the collar."),
        ("Подвижная чашка левого плеча подвешена на плоских шарнирах. Под краской на одном из них выбито MANTIS.","The left shoulder cup rides on flat pivots. MANTIS is stamped under the paint on one of them."),
        ("На правой чашке — матовая выемка под приклад. Даже под лупой на кромке не видно следов фрезы.","The right cup has a matte stock recess. Even under magnification its rim bears no tool marks."),
        ("Подвес напашника ходит по двум направляющим. Даже в снятом состоянии нижний край ищет вертикаль.","The apron hangs on two runners. Even off the carrier its lower edge seeks the vertical."),
        ("Узкие ламели левого наруча скользят одна под другой. На сгибе остаётся место под часы.","The left bracer uses sliding lamellae. A gap at the wrist leaves room for a watch."),
        ("На внутренней дуге правого наруча видны контакты. К чему они подключались, в ведомости не указано.","Contacts line the inner arc of the right bracer. Their counterpart is missing from the manifest."),
        ("На левой набедренной секции отпечатался серийный номер чужой кобуры. Сам композит остался гладким.","A holster serial has rubbed onto the left thigh panel. The composite underneath is perfectly smooth."),
        ("Правая секция собрана из трёх лент разной жёсткости. При ходьбе они расходятся веером.","Three bands of different stiffness fan out across the right thigh with each step."),
        ("Гребень левого щитка отлит заодно с керамическим сердечником. Изнутри он полый.","The ridge of the left greave is integral to its ceramic core. Viewed from inside, it is hollow."),
        ("На правом щитке под лаком сохранилась белая риска. По ней на заводе выставляли угол под коленом.","A white index line beneath the right greave’s lacquer marks the original knee alignment."),
        ("Задняя секция пояса складывается вдоль двух тёмных швов. На сгибах вместо заклёпок стоит гибкая керамика.","The rear pelvic panel folds along two dark seams. Flexible ceramic takes the place of rivets.")
        };
        static readonly (string ru, string en)[] Liners ={
        ("В грудной пакет вплетена сеть тоньше волоса. Техники N.O.C. читали по ней историю нагрузок.","A hair-fine mesh in the chest liner once let N.O.C. technicians read its stress history."),
        ("Вдоль позвоночника тянется канал термоотвода. У верхней кромки до сих пор держится запах озона.","A thermal channel runs down the spine. The top seam still smells faintly of ozone."),
        ("Волокно на левом боку уложено по спирали. Пакет можно свернуть в ладони, но трудно скрутить.","Spiral fibres let the left liner roll into a palm while resisting torsion."),
        ("Внешний слой правого пакета реагирует на разрыв нити. На повреждённой ткани проступает янтарная клетка.","When a thread breaks in the right liner, an amber grid rises through the outer fabric."),
        ("Воротник из полого волокна сохраняет форму даже после долгого хранения в сложенном виде.","Hollow filaments let the neck liner spring back after months in a folded carrier."),
        ("Плечевой пакет слева прошит по дуге. Внутренние слои смещаются вместе с поднятой рукой.","Arced stitching lets the left shoulder liner slide with the raised arm."),
        ("Поверх правого плеча лежит полоска вязкой мембраны. На морозе она остаётся мягкой.","A narrow viscoelastic membrane stays pliable across the right shoulder in the cold."),
        ("В нижней части фартука спрятана гибкая сетка. Медики называют эту деталь страховкой от плохих новостей.","A flexible mesh lines the apron. Medics call this one insurance against bad news."),
        ("В левом рукаве волокно меняет направление у локтя. Следы сгиба исчезают за несколько секунд.","The left sleeve changes weave at the elbow. Creases disappear in seconds."),
        ("Правый пакет прячет под тканью узкий демпфер. Если согнуть его у уха, слышен сухой щелчок.","A narrow damper hides in the right liner. Bend it by your ear and it clicks once."),
        ("Левый пакет разбит на гибкие карманы с арамидным наполнителем. Швы на ощупь почти не различимы.","Flexible aramid cells line the left thigh. The seams are almost impossible to feel."),
        ("Внутри правого пакета видны нити медного цвета. Тестер показывает разрыв в любом направлении.","Copper-coloured filaments run across the right thigh. A meter reads open circuit in every direction."),
        ("Под левым коленом ткань плетётся в два встречных слоя. На изнанке осталась метка зимней серии.","Two opposing weaves meet below the left knee. A winter production mark survives on the reverse."),
        ("На правой голени наружная сетка покрыта эластомером. К ней почти не липнет бетонная пыль.","An elastomer skin on the right shin sheds all but the finest concrete dust."),
        ("Мягкая секция на поясницу и таз. В цеховом журнале она проходит под именем «последний аргумент».","A flexible lower back and pelvic pad. The workshop ledger calls it the last argument.")
        };
        static readonly (string ru, string en)[] Helmet ={
        ("Под куполом спрятаны радиальные рёбра из вспененного металла. Сквозь них просвечивает двойная золотая риска.","Foamed-metal ribs radiate under the crown. Two gold slashes shine through."),
        ("Затылочная пластина замыкает силовую дугу шлема. На торце выжжен номер протокола допуска.","The nape plate closes the helmet’s load ring. A clearance code is burned into its edge."),
        ("Оптическая керамика поляризует свет. Если смотреть на визор сбоку, он кажется сплошным чёрным металлом.","Polarised optical ceramic makes the visor look like solid black metal from the side."),
        ("Сотовая челюстная вставка огибает решётку респиратора. Каждая ячейка имеет собственный серийный код.","The jaw insert wraps around the respirator grille. Each cell has its own serial code."),
        ("Два височных лепестка на единой шине. Под крышкой сохранилось гнездо закрытой связи N.O.C.","Two temple petals share a bus. A sealed N.O.C. comms socket sits under the cover.")
        };
        static string Pick((string ru, string en) pair, bool ru) => ru ? pair.ru : pair.en;
        public static string Description(int id, bool ru)
        {
            string lead = ru ? "Секретная разработка малоизвестной теневой ЧВК N.O.C.\n\n" : "A classified project of N.O.C., a little-known private military company operating in the shadows.\n\n";
            if (id >= 10 && id < 15)
                return lead + Pick(Helmet[id - 10], ru) + (ru ? "\nБР6 · 2 500 ед. · 20 г. Подходит в соответствующий отсек шлема." : "\nClass 6 · 2,500 points · 20 g. Fits the matching helmet socket.");
            if (id >= 20 && id < 50)
            {
                int zone = (id - 20) / 2;
                bool liner = id % 2 == 1;
                return lead + Pick((liner ? Liners : Plates)[zone], ru) + "\n" + Protection.Part(false, zone, ru) + " · " +
                    (ru ? (liner ? "БР4 · 10 г" : "БР6 · 40 г") : "Class " + (liner ? "4 · 10 g" : "6 · 40 g")) +
                    (ru ? " · 2 500 ед. Универсальная вставка для соответствующей зоны брони и бронеразгрузок." : " · 2,500 points. Universal insert for the matching zone of armour and armoured rigs.");
            }
            switch (id)
            {
                case 1:
                    return lead + (ru ? "N-01 «Забрало». Под чёрной оболочкой сходятся пять сменных секций БР6. Квадратная площадка принимает Q4 и совместимые приборы. Под респиратором есть место для маски. На заводской пломбе две золотые черты." : "N-01 Visor. Five replaceable class 6 sections meet under the black shell. Its square shroud takes the Q4 and compatible devices. A mask fits beneath the respirator. Two gold strokes mark the factory seal.");
                case 2:
                    return lead + (ru ? "N-02 «Панцирь». Под каждой из пятнадцати керамических секций БР6 лежит отдельный пакет БР4. При осмотре техник вычеркнул из накладной лишний ноль. Весы упорно показывали 1 550 граммов." : "N-02 Carapace. Each of the fifteen class 6 ceramic sections sits over its own class 4 liner. The inspector crossed a zero off the manifest. The scales kept reading 1,550 grams.");
                case 3:
                    return lead + (ru ? "N-03 «Гребень». Тринадцать карманов на гибкой силовой раме, 25 ячеек. Центральные подсумки расходятся веером поверх N-02. Внутри одного из широких карманов остался круглый отпечаток барабана BREACH." : "N-03 Comb. Thirteen pockets on a flexible frame, 25 cells. The central pouches fan out over the N-02. One wide pocket still bears the imprint of BREACH’s drum.");
                case 4:
                    return lead + (ru ? "N-04 «Складень». Каркас из лент с памятью формы держит груз у спины. На бирке указано 120 литров, под ней — сетка 8 × 15. Кладовщик обвёл обе цифры и трижды расписался." : "N-04 Fold. Shape-memory bands hold the load close to the back. The tag reads 120 litres over an 8 × 15 grid. The quartermaster circled both figures and signed three times.");
                case 5:
                    return lead + (ru ? "Q4 «Полночь». Четыре канала сводят ночную картину с тепловой. В стекле контуры плывут, за тканью едва различимы. Дальномер гаснет, когда цель уходит за стену. Днём автоматика приглушает свет." : "Q4 Midnight. Four channels combine night vision with thermal contrast. Glass softens outlines. Fabric leaves a faint trace. The range display drops out behind solid cover. Automatic gain reduces glare in daylight.");
                case 6:
                case 80:
                case 82:
                    return lead + (ru ? "Куртка «Вторая кожа». В подкладке запаяны нити с переменной жёсткостью. Постоянная защита БР2+ для корпуса и рук. После покупки верх остаётся в гардеробе владельца." : "Second Skin jacket. Variable-stiffness filaments are sealed into the lining. Permanent II+ protection for the torso and arms. Buying it unlocks the upper outfit in your wardrobe.");
                case 7:
                case 81:
                case 83:
                    return lead + (ru ? "Брюки «Нулевой шаг». Внутри пояса спрятан контур разгрузки, в швах — упругие ленты. Встроенная защита ног БР2+ сохраняется без ремонта. После покупки низ остаётся в гардеробе." : "Zero Step trousers. Elastic bands in the seams run into a load-bearing belt. Integrated II+ leg protection requires no repairs. Buying them unlocks the lower outfit in your wardrobe.");
                case 8:
                    return (ru ? "BLACK CLEARANCE. Персональный жетон BASTION. В керамику впаяна полоска памяти с журналом выездов. Последняя запись обновляется даже после гибели владельца." : "BLACK CLEARANCE. BASTION’s personal tag. A memory strip sealed in ceramic stores the deployment log. The last entry keeps updating after the bearer’s death.");
                case 60:
                    return lead + (ru ? "Серия А, 7,62 × 39. На гильзе две риски вместо клейма. В ведомости один номер партии на двоих — BASTION и MANTIS." : "Series A, 7.62 × 39. Two slashes replace the headstamp. BASTION and MANTIS share a single lot number in the ledger.");
                case 61:
                    return lead + (ru ? "Серия B для «Сайги». Полимерная оболочка с оптическим кодом. В журнале выдачи BREACH вместо подписи оставил круг от барабана." : "Series B for the Saiga. An optical code lies under the polymer hull. BREACH left a drum imprint in the issue log instead of signing.");
                case 62:
                    return lead + (ru ? "Серия G, 7,62 × 54R. Метка партии видна лишь под косым светом. Последняя запечатанная коробка числилась за GRIM." : "Series G, 7.62 × 54R. The lot mark appears only in raking light. The last sealed box was signed out to GRIM.");
                default:
                    throw new ArgumentOutOfRangeException(nameof(id));
            }
        }
        public static string Fragment(bool ru) => ru ?
            "В журнале Завода сохранилась запись о четырёх пропусках на одну фамилию. Камера у турникета сняла четыре разных шлема. Через минуту в цехах прозвучали три коротких гудка. С тех пор диспетчеры называют эту смену Ноктюрном." :
            "The Factory ledger lists four passes under one surname. The turnstile camera recorded four different helmets. A minute later three short tones sounded across the workshops. Dispatchers have called that shift Nocturne ever since.";
    }
}
