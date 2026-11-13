using System.Collections.Generic;
using UnityEngine;

namespace SeatSeven
{
    public enum Language { English, Chinese }

    /// <summary>Every piece of text the game shows, by key. Each row: key, English, Simplified Chinese.</summary>
    public static class Loc
    {
        const string LanguageKey = "s7.language";

        // Built on first use: a field initialiser here would run before Table below is filled in.
        static Dictionary<string, string[]> rows;
        static Language? language;

        static Dictionary<string, string[]> Rows => rows ?? (rows = BuildRows());

        public static event System.Action Changed;

        public static Language Current
        {
            get
            {
                if (language == null)
                {
                    bool chinese = Application.systemLanguage == SystemLanguage.Chinese ||
                                   Application.systemLanguage == SystemLanguage.ChineseSimplified ||
                                   Application.systemLanguage == SystemLanguage.ChineseTraditional;
                    language = (Language)PlayerPrefs.GetInt(LanguageKey, chinese ? (int)Language.Chinese : (int)Language.English);
                }
                return language.Value;
            }
            set
            {
                language = value;
                PlayerPrefs.SetInt(LanguageKey, (int)value);
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }

        public static string T(string key)
        {
            if (!Rows.TryGetValue(key, out var row)) return key;
            return row[1 + (int)Current];
        }

        public static string F(string key, params object[] args) => string.Format(T(key), args);

        public static bool Has(string key) => Rows.ContainsKey(key);

        public static string Name(PassengerDef p) => T("name." + p.Id);

        static Dictionary<string, string[]> BuildRows()
        {
            var rows = new Dictionary<string, string[]>();
            foreach (var row in Table) rows[row[0]] = row;
            return rows;
        }

        static readonly string[][] Table =
        {
            // Menus.
            new[] { "game.title", "SEAT No.<color=#F2A900>7</color>", "<color=#F2A900>七</color>号座位" },
            new[] { "game.subtitle", "七号座位", "SEAT No.7" },
            new[] { "game.tagline", "This train always has a little accident. Luckily, seat 7 is always lucky.\nThe question is: who should sit there?", "这趟列车总会发生一点意外。幸好，7号座位永远有好运。\n问题是——谁该坐在那里？" },
            new[] { "game.oddity", "There are only six seats. There is always a seat 7.", "车厢里只有六个座位，却永远有一个7号座位。" },
            new[] { "menu.play", "PLAY", "开始" },
            new[] { "menu.continue", "CONTINUE", "继续" },
            new[] { "menu.levels", "STATIONS", "选择站点" },
            new[] { "menu.language", "中文", "English" },
            new[] { "menu.back", "BACK", "返回" },
            new[] { "menu.menu", "MENU", "菜单" },
            new[] { "menu.choose", "CHOOSE A STATION", "选择站点" },
            new[] { "menu.locked", "Clear the station before", "先通过上一站" },
            new[] { "menu.thanks", "You've cleared every station. Thanks for riding!", "你已经通过所有站点。谢谢乘坐！" },
            new[] { "menu.sound_on", "SOUND: ON", "声音：开" },
            new[] { "menu.music_on", "MUSIC: ON", "音乐：开" },
            new[] { "menu.music_off", "MUSIC: OFF", "音乐：关" },
            new[] { "menu.sound_off", "SOUND: OFF", "声音：关" },
            new[] { "plan.seven_title", "The 7 plate", "7号牌" },
            new[] { "menu.credit", "Made for Unity Game Jam 2026 · Theme: Lucky Number", "Unity Game Jam 2026 参赛作品 · 主题：幸运数字" },

            // Planning.
            new[] { "plan.level", "STATION {0}", "第 {0} 站" },
            new[] { "plan.route", "ON THE WAY", "沿途会发生" },
            new[] { "plan.wishes", "WISHES (BONUS)", "心愿（加分）" },
            new[] { "plan.tip", "TIP", "提示" },
            new[] { "plan.moves", "Moves {0}", "移动 {0}" },
            new[] { "plan.par", "Best {0}", "最佳 {0}" },
            new[] { "plan.undo", "UNDO", "撤销" },
            new[] { "plan.reset", "RESET", "重置" },
            new[] { "plan.depart", "DEPART", "发车！" },
            new[] { "plan.seven", "Seat 7 turns one accident into a lucky coincidence. Luck can't stop cold, fear or loneliness.", "7号座位能把一次意外变成幸运的巧合。但好运挡不住寒冷、害怕和孤单。" },
            new[] { "plan.seven_short", "Seat 7 cancels one accident. It can't fix cold, fear or loneliness.", "7号座位能化解一次意外，但挡不住寒冷、害怕和孤单。" },
            new[] { "plan.controls", "Left-drag: passengers or the 7  ·  Right-drag: turn view  ·  Wheel: zoom  ·  C: reset", "左键拖动乘客或7号牌 · 右键拖动旋转视角 · 滚轮缩放 · C 复位" },
            new[] { "plan.forward", "Direction of travel", "前进方向" },
            new[] { "plan.view", "VIEW", "复位视角" },
            new[] { "plan.drag", "Drag passengers to swap seats. Drag the golden 7 plate to move the luck.", "拖动乘客交换座位，拖动金色7号牌转移好运。" },
            new[] { "plan.times", "×{0}", "×{0}" },
            new[] { "plan.blocked", "Broken seat", "坏掉的座位" },

            // Trip.
            new[] { "trip.depart", "Departing!", "发车！" },
            new[] { "trip.arrive", "Arriving", "到站" },
            new[] { "trip.fast", "FASTER ×2", "加速 ×2" },
            new[] { "trip.luck_spent", "Luck used up!", "好运用完了！" },

            // Results.
            new[] { "result.safe", "Everyone arrived safely!", "全员平安抵达！" },
            new[] { "result.fail", "Not everyone arrived in one piece...", "有人没能平安抵达……" },
            new[] { "result.star_safe", "Safe arrival", "平安抵达" },
            new[] { "result.star_wish", "Every wish granted", "满足全部心愿" },
            new[] { "result.star_par", "In {0} moves or fewer", "不超过 {0} 步" },
            new[] { "result.next", "NEXT STATION", "下一站" },
            new[] { "result.adjust", "ADJUST SEATS", "调整座位" },
            new[] { "result.replay", "REPLAY", "重玩" },
            new[] { "result.final", "FINISH", "完成" },
            new[] { "result.wish_missed", "{0}'s wish wasn't granted.", "{0}的心愿没有实现。" },

            // Hazards.
            new[] { "hazard.tunnel", "Tunnel", "隧道" },
            new[] { "hazard.wind", "Cold wind", "冷风" },
            new[] { "hazard.brake", "Sudden brake", "急刹车" },
            new[] { "hazard.curve", "Sharp curve", "急转弯" },
            new[] { "hazard.ticket", "Ticket check", "查票" },
            new[] { "hazard.ticket.desc", "The conductor checks tickets: a ticket holder must sit in the seat showing their number. The 7 plate covers the number of the seat it stands on.", "列车员查票：持票乘客必须坐在号码相符的座位上。7号牌会盖住所在座位原来的号码。" },
            new[] { "hazard.tunnel.desc", "The lights go out. Seats with a broken lamp go dark: a timid passenger there needs someone right beside them.", "灯会熄灭，灯坏的座位会陷入黑暗：坐在那里的胆小乘客，身边必须有人陪。" },
            new[] { "hazard.wind.desc", "Cold air pours through the draughty window. A child sitting there catches a cold.", "冷风从漏风的窗户灌进来。坐在那里的小孩会着凉。" },
            new[] { "hazard.brake.desc", "Loose luggage falls on the seat below. Tall passengers catch it.", "松动的行李会砸向下面的座位。高个子能接住。" },
            new[] { "hazard.curve.desc", "The low lamp swings out and only reaches tall heads. Carsick passengers must face the way the train goes.", "低垂的吊灯甩出，只会撞到高个子。晕车的乘客必须面朝前进方向。" },

            // Passenger kinds.
            new[] { "kind.adult", "Traveller", "普通乘客" },
            new[] { "kind.kid", "Child", "小孩" },
            new[] { "kind.timid", "Timid", "胆小鬼" },
            new[] { "kind.tall", "Tall", "高个子" },
            new[] { "kind.adult.desc", "No special needs.", "没有特别的需要。" },
            new[] { "kind.kid.desc", "Catches a cold in a draughty seat. Too short for the lamp to reach.", "坐在漏风的位置会着凉。个子矮，吊灯碰不到。" },
            new[] { "kind.timid.desc", "In a dark seat, needs someone sitting right beside them.", "坐在黑暗的座位上时，身边必须有人。" },
            new[] { "kind.tall.desc", "Catches falling luggage, but the swinging lamp hits their head.", "能接住掉下的行李，但吊灯会撞到头。" },
            new[] { "kind.carsick", "Carsick", "晕车" },
            new[] { "kind.carsick.desc", "On a sharp curve, feels sick unless facing the way the train goes (see the arrow on the floor).", "急转弯时如果没有面朝前进方向（看地上的箭头），就会晕车。" },
            new[] { "rival.desc", "Rivals with {0}: they won't sit side by side or face to face.", "和{0}是冤家：不能并排坐，也不能面对面坐。" },
            new[] { "ticket.desc", "Ticket for seat {0}.", "车票：{0}号座位。" },
            new[] { "pair.desc", "Travelling with {0}: they must sit side by side.", "和{0}同行：两人必须并排坐。" },

            // Wishes.
            new[] { "wish.window", "{0} wants a window seat", "{0}想坐靠窗的位置" },
            new[] { "wish.door", "{0} wants to sit by the door", "{0}想坐靠门的位置" },
            new[] { "wish.forward", "{0} wants to face forward", "{0}想面朝前进方向" },
            new[] { "wish.backward", "{0} wants to face backward", "{0}想背对前进方向" },
            new[] { "wish.nextto", "{0} wants to sit next to {1}", "{0}想坐在{1}旁边" },
            new[] { "wish.across", "{0} wants to sit across from {1}", "{0}想坐在{1}对面" },
            new[] { "wish.seven", "{0} wants seat 7", "{0}想坐7号座位" },

            // What happened.
            new[] { "out.apart", "{0} and {1} couldn't sit together.", "{0}和{1}没能坐在一起。" },
            new[] { "out.scared", "{0} was terrified, alone in the dark.", "{0}独自坐在黑暗里，吓坏了。" },
            new[] { "out.chilled", "{0} caught a cold by the draughty window.", "{0}在漏风的窗边着凉了。" },
            new[] { "out.bonked", "A suitcase landed on {0}.", "行李砸到了{0}。" },
            new[] { "out.bonked_spent", "A suitcase landed on {0}. Seat 7's luck was already used up.", "行李砸到了{0}。7号座位的好运已经用掉了。" },
            new[] { "out.lamphit", "The lamp hit {0} on the head.", "吊灯撞到了{0}的头。" },
            new[] { "out.lamphit_spent", "The lamp hit {0} on the head. Seat 7's luck was already used up.", "吊灯撞到了{0}的头。7号座位的好运已经用掉了。" },
            new[] { "out.quarrel", "{0} and {1} started a quarrel.", "{0}和{1}吵起来了。" },
            new[] { "out.sick", "{0} got carsick, facing backward on the curve.", "{0}背对前进方向，在急弯上晕车了。" },
            new[] { "out.wrongseat", "{0} wasn't in seat {1}, the seat on the ticket.", "{0}没有坐在车票上的{1}号座位。" },
            new[] { "pop.quarrel", "Hmph!", "哼！" },
            new[] { "pop.sick", "Ugh... so dizzy", "呜……好晕" },
            new[] { "pop.steady", "Doing fine", "还好还好" },
            new[] { "pop.ticketok", "Ticket OK", "票没问题" },
            new[] { "pop.wrongseat", "Wrong seat!", "坐错位置了！" },
            new[] { "pop.conductor", "Tickets, please!", "请出示车票！" },
            new[] { "pop.together", "Together", "在一起" },
            new[] { "pop.apart", "Where are you?", "你在哪？" },
            new[] { "pop.comforted", "Glad you're here", "还好有你" },
            new[] { "pop.scared", "Eek! So dark!", "好黑！" },
            new[] { "pop.chilled", "Achoo!", "阿嚏！" },
            new[] { "pop.shrugs", "Brr", "好冷" },
            new[] { "pop.bonked", "Ouch!", "哎哟！" },
            new[] { "pop.caught", "Got it!", "接住了！" },
            new[] { "pop.lucky", "Lucky 7!", "幸运7！" },
            new[] { "pop.lucky_luggage", "An umbrella popped open!", "雨伞刚好弹开了！" },
            new[] { "pop.lucky_lamp", "Sneezed just in time!", "刚好打了个喷嚏！" },
            new[] { "pop.empty", "Thud", "咚" },
            new[] { "pop.lamphit", "Bonk!", "咚！" },
            new[] { "pop.lampmiss", "Whoosh", "呼——" },

            // Names.
            new[] { "name.lin", "Mr. Lin", "林先生" },
            new[] { "name.rosa", "Rosa", "罗莎" },
            new[] { "name.hu", "Grandpa Hu", "胡爷爷" },
            new[] { "name.may", "Auntie May", "梅姨" },
            new[] { "name.sam", "Sam", "阿森" },
            new[] { "name.kenji", "Kenji", "健二" },
            new[] { "name.mia", "Mia", "米娅" },
            new[] { "name.bobo", "Bobo", "波波" },
            new[] { "name.leo", "Leo", "里奥" },
            new[] { "name.pip", "Pip", "小皮" },
            new[] { "name.dan", "Big Dan", "大丹" },
            new[] { "name.olga", "Olga", "奥尔加" },
            new[] { "name.nora", "Nora", "诺拉" },
            new[] { "name.felix", "Felix", "菲利克斯" },
            new[] { "name.viv", "Viv", "薇薇" },
            new[] { "name.max", "Max", "马克斯" },

            // Levels.
            new[] { "l1.name", "The Morning Train", "早班车" },
            new[] { "l1.story", "The rack above one seat has come loose. When the train brakes, whatever is up there comes down.", "有个座位上方的行李架松了。列车一刹车，上面的东西就会掉下来。" },
            new[] { "l1.tip", "Drag Mr. Lin to another seat, then press Depart.", "把林先生拖到别的座位，然后点「发车」。" },
            new[] { "l2.name", "Rush Hour", "高峰时段" },
            new[] { "l2.story", "Every seat is taken. Someone has to sit under the loose rack.", "座位全满了，总得有人坐在松动的行李架下面。" },
            new[] { "l2.tip", "Drag the golden 7 plate onto that seat. Seat 7 turns one accident into a lucky coincidence.", "把金色的7号牌拖到那个座位上。7号座位能把一次意外变成幸运的巧合。" },
            new[] { "l3.name", "The Draughty Window", "漏风的窗" },
            new[] { "l3.story", "One window won't close, and Mia has already taken the seat beside it. It happens to be seat 7.", "有扇窗户关不上，米娅已经坐在旁边了——偏偏还是7号座位。" },
            new[] { "l3.tip", "Luck stops accidents. It can't keep anyone warm.", "好运能挡住意外，却挡不住寒冷。" },
            new[] { "l4.name", "Family Trip", "一家出游" },
            new[] { "l4.story", "Two racks are loose and there is only one 7. Rosa and Mia are travelling together.", "两个行李架都松了，7号牌却只有一块。罗莎和米娅是一起出门的。" },
            new[] { "l4.tip", "Companions must sit side by side on the same bench. A tall passenger catches falling luggage.", "同行的人必须在同一排并排坐。高个子能接住掉下来的行李。" },
            new[] { "l5.name", "The Long Tunnel", "长隧道" },
            new[] { "l5.story", "The reading lamps on one bench are broken, and the tunnel is long. Leo hates the dark.", "有一排的阅读灯坏了，隧道又很长。里奥最怕黑。" },
            new[] { "l5.tip", "A timid passenger in a dark seat needs someone right beside them. The seat across doesn't count.", "胆小的乘客坐在暗处时，旁边必须有人。对面的座位不算。" },
            new[] { "l6.name", "Mountain Pass", "盘山弯道" },
            new[] { "l6.story", "Sharp curves ahead, and two low lamps. Both tall passengers sit right under them.", "前方连续急弯，还有两盏低垂的吊灯。两个高个子正好坐在下面。" },
            new[] { "l6.tip", "The lamp only reaches tall heads. Tall passengers are more use under loose luggage.", "吊灯只会撞到高个子。让高个子坐到松动的行李下面更合适。" },
            new[] { "l7.name", "Luck Runs Once", "好运只有一次" },
            new[] { "l7.story", "One rack holds two suitcases, and the driver will brake twice.", "有个行李架上放着两个箱子，司机还会刹车两次。" },
            new[] { "l7.tip", "Seat 7 saves its passenger from one accident only. After that, the luck is spent.", "7号座位只能化解一次意外，好运用完就没有了。" },
            new[] { "l8.name", "Last Stop", "终点站" },
            new[] { "l8.story", "On the last run everything goes wrong. A middle seat is broken, so the seats at either end of that bench have no neighbour.", "末班车上什么都会出错。有排中间的座位坏了，那一排两头的座位旁边都没有人。" },
            new[] { "l9.name", "The Conductor", "查票员" },
            new[] { "l9.story", "A conductor is on board today. Three passengers hold tickets for particular seats, and the 7 plate is covering seat 1.", "今天有列车员查票。三位乘客拿着指定座位的车票，而7号牌正好盖住了1号座位。" },
            new[] { "l9.tip", "A ticket holder must sit in the seat showing their number. Wherever the 7 plate stands, that seat's own number disappears.", "持票乘客必须坐在号码相符的座位上。7号牌放在哪个座位，那个座位原来的号码就看不见了。" },
            new[] { "l10.name", "A Ticket for Seven", "七号车票" },
            new[] { "l10.story", "Bobo's ticket says seat 7. Wherever the 7 plate goes, Bobo has to follow.", "波波的车票上写着7号。7号牌放在哪里，波波就得坐到哪里。" },
            new[] { "l10.tip", "Two racks are loose but there is only one 7. Who can catch the other suitcase?", "两个行李架都松了，7号牌却只有一块。另一个箱子谁来接？" },
            new[] { "l11.name", "Old Rivals", "老冤家" },
            new[] { "l11.story", "Viv and Max haven't spoken in years. Seat them side by side or face to face and the shouting starts.", "薇薇和马克斯多年不说话。只要让他们并排坐或面对面坐，就会吵起来。" },
            new[] { "l11.tip", "Rivals can sit diagonally: a window seat and the door seat on the other bench, for example.", "冤家可以斜着坐，比如一个靠窗，另一个坐在对面那排靠门。" },
            new[] { "l12.name", "Winding Road", "九曲十八弯" },
            new[] { "l12.story", "Mountain curves ahead. Nora and Felix get carsick unless they face the way the train is going.", "前方是山路急弯。诺拉和菲利克斯只有面朝前进方向才不会晕车。" },
            new[] { "l12.tip", "Follow the arrow on the floor: only the bench whose passengers face that way is safe for the carsick.", "看地上的箭头：只有面朝箭头方向的那一排，晕车的乘客才坐得住。" },
            new[] { "l13.name", "Night Express", "夜行快车" },
            new[] { "l13.story", "A night train with a broken seat. The seats either side of it have no neighbour, and Pip hates the dark.", "夜班车上有个座位坏了，它两边的座位都没有邻座，小皮又最怕黑。" },
            new[] { "l13.tip", "Start with the passengers who have only one or two places they can sit.", "先安排那些只有一两个位置能坐的乘客。" },
            new[] { "l14.name", "Double Trouble", "祸不单行" },
            new[] { "l14.story", "Two brakes, a curve and a cold window. One rack drops twice, and a lamp hangs over another loose rack.", "两次急刹车、一个急弯，还有漏风的窗。一个行李架会掉两次，另一个松动的架子上方还挂着吊灯。" },
            new[] { "l14.tip", "Under a rack that drops twice, only a tall passenger is safe. Where a lamp and a rack meet, think about who the 7 should protect.", "会掉两次行李的架子下面，只有高个子坐得安全。吊灯和行李架都在的座位，想想7号牌该保护谁。" },
            new[] { "l15.name", "Holiday Crowd", "假日人潮" },
            new[] { "l15.story", "Holiday rush: four tickets, a family, a timid passenger, and Grandpa Hu with a ticket for seat 7.", "假日人潮：四张车票、一家人、一个胆小鬼，还有拿着7号车票的胡爷爷。" },
            new[] { "l15.tip", "Grandpa Hu sits wherever the 7 plate goes, so put the 7 where luck is needed.", "7号牌放在哪，胡爷爷就坐哪，所以把7号牌放在需要好运的地方。" },
            new[] { "l16.name", "The Last Seven", "最后的七" },
            new[] { "l16.story", "Every rule at once, and only one seating gets everyone there.", "所有规则一起来，只有一种安排能让大家平安到站。" },
            new[] { "l16.tip", "Mia's ticket says 7 and Max's says 1. Work out where the 7 plate must go first.", "米娅的车票是7号，马克斯的是1号。先想清楚7号牌必须放在哪。" },
            new[] { "l8.tip", "Work it out step by step: who can only sit in one place?", "一步步推理：谁只能坐在一个地方？" },
        };
    }
}
