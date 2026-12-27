using System.Collections.Generic;
using UnityEngine;

// What people have to say: about the hour, the weather, the district they stand in, their work. Picked by what fits at this moment; nobody says the same thing twice in a row.
public static class TalkLines
{
    static readonly string[] morning = {
        "Morning! You eat already?", "Every morning the same: lift, train, lift. At least the kopi is good.", "I leave home at seven and the train is already full. Where do all these people come from?", "Before eight the air is still nice. After that, sauna.",
        "The uncle at the kopi stall knows my order by heart. That's how I know I should cook more.", "My alarm rings three times. The third time my mother rings.", "If you want a seat on the bus, walk one stop back. Don't tell everybody." };
    static readonly string[] noon = {
        "Lunch hour. If I don't go now, no table.", "You see a packet of tissue on a table, that table is taken. Works better than a lock.", "Twelve to two everywhere is queue. I eat at eleven, like an old man.", "The longest queue has the best food. Or the slowest auntie. You find out after half an hour.",
        "Chicken rice again. I say that every day, and every day I'm happy.", "Five dollars for lunch still can. You just must know where." };
    static readonly string[] evening = {
        "Finally knock off. My brain switched off at four already.", "Evening is the best time here. Everybody comes down to walk.", "The void deck is full of children at this hour. Noisy, but I'd miss it.", "I'm supposed to buy dinner on the way. What should I buy? Every day the same question.",
        "At six the lift takes forever. I live on the ninth floor, so I wait.", "You see the sky just now? Orange like a papaya. Nobody looked up." };
    static readonly string[] night = {
        "So late already and still so warm.", "The last train won't wait, so I don't stay long.", "At night you hear how quiet this city can be. I like it.", "Supper is the best meal. No one can say it's lunch and you're late.",
        "I can't sleep, so I walk. Better than counting ceiling fans.", "My father drove at night for thirty years. He said the city tells you its secrets after midnight." };
    static readonly string[] rain = {
        "This rain came from nowhere. Five minutes ago, blue sky.", "I have three umbrellas. All of them are at home.", "Wait ten minutes, it stops. If not, wait another ten.", "When it rains, the drains are like rivers. My grandson is delighted.",
        "Good for the plants. Bad for my shoes.", "At least the rain makes it cool. For five minutes." };
    static readonly string[] hot = {
        "Hot, right? They say it's the humidity. I say it's everything.", "I walk from shop to shop just for the air-con.", "One iced lime juice and I'm a human being again.", "Drink water, ah. You look like you're melting.",
        "Today even the cats lie flat.", "People go overseas for the sun. We go overseas to get away from it." };
    static readonly string[] general = {
        "My mother-in-law found out I bought ready-made curry paste. We don't speak of it.", "I moved flats last year. Same block, other floor. My things took longer to pack than to carry.", "My neighbour plays the erhu. He's improving. Slowly.",
        "Somebody left a very nice chair by the lift. I walked past four times. Now it's in my living room.", "My daughter says I should exercise. I told her I carry the rice.", "I'm learning to bake. The smoke detector works very well.",
        "I've queued for things without knowing what they were. Twice.", "The aunties downstairs know everything before the news does.", "I had a plan for today. Then I sat down.", "They're building something again. They're always building something again.",
        "My cousin wants to open a café. Everybody's cousin wants to open a café.", "I counted: forty-two plants on my corridor. My neighbour has forty-three. I'm going shopping.", "You know what I like here? You can be lost and still find food.",
        "My phone says I walked nine thousand steps. Mostly to the fridge.", "I promised myself no more bubble tea. That was before I saw the queue.", "Every weekend we say beach. Every weekend we go to the mall.",
        "Somebody returned my wallet last week, with everything in it. Made my month.", "The best mango is never the prettiest one. Same with people." };
    static readonly string[] office = {
        "My meeting could have been a message. The message could have been nothing.", "They gave us a new coffee machine. Now nobody works, but we're all awake.", "I have a spreadsheet for my spreadsheets.", "My boss says 'quick chat'. I bring a jacket and a snack.",
        "Payday is Friday. By Monday we're only good friends again.", "I sit all day and I'm tired. Explain that to a builder." };
    static readonly string[] student = {
        "I have a test tomorrow. So now I'm outside, obviously.", "Tuition after school, homework after tuition. Then I sleep on the bus.", "Our uniform has one advantage: no need to think in the morning.", "Chemistry I understand. It's the exam that doesn't understand me.",
        "The canteen auntie gives you extra if you say please. Most people don't try it.", "We're saving for a class trip. At this speed, as pensioners." };
    static readonly string[] builder = {
        "Up there you see the whole city. Best office in town, no aircon.", "We poured concrete until midnight. It doesn't like to wait.", "People complain about the noise, then they want a flat in it.", "First thing you learn: check your harness. Second thing: check your friend's.",
        "I send money home every month. My daughter starts school this year.", "Boots on by seven. By eight I need a new shirt." };
    static readonly string[] elderly = {
        "All this was kampong once. We had chickens. Now we have parking.", "I walk every day, five rounds. The doctor is satisfied, my knees are not.", "Young people always rushing. The food will still be there. Usually.", "My husband and I met at a bus stop. The bus was late. Lucky.",
        "I play chess at the void deck at four. I haven't won since March.", "I've had the same umbrella since before you were born.", "At my age you say hello to everyone. Maybe you know them." };
    static readonly string[] cleaner = {
        "You put the tray back, I say thank you. It's a simple world.", "I start at five. By the time you wake up, the place shines.", "People drop things right next to the bin. Next to it! It's a talent.", "Forty tables, two hands. Good exercise.", "Somebody drew a face on the wall. Quite well done, actually. Still had to go." };
    static readonly string[] rider = {
        "Fifteenth floor, no lift upgrading this week. Guess who took the stairs.", "Rain means more orders and wet socks. You take both.", "The food is hot, the customer is hungry, the light is red. That's my whole life.", "They always write 'call when you arrive'. Then they don't pick up.",
        "I know every shortcut in this town. And every dog." };
    static readonly string[] jogger = { "Can't stop, my watch is counting!", "Two more kilometres. I say that every time.", "I run so that I can have supper. It's a fair deal.", "The trick is to go before the sun does.", "Knees are fine, lungs are fine, motivation is the problem." };
    static readonly string[] tourist = {
        "Excuse my sweat. It was four degrees when I left home.", "I've eaten six times today. Nobody warned me.", "Is it always this warm, or did I pick the week?", "I've taken forty pictures of one tree. It has other trees growing on it!", "Everything works here. It's a bit suspicious.",
        "I came for the gardens and stayed for the noodles.", "I asked for not spicy. We have different ideas of not spicy." };
    static readonly Dictionary<City.Look, string[]> places = new Dictionary<City.Look, string[]>
    {
        { City.Look.Towers, new[] { "In these towers they change the carpets more often than the people.", "Down here at the weekend you can hear your own footsteps." } }, { City.Look.Civic, new[] { "My grandmother swore an oath in one of these halls. She wouldn't tell us which.", "Nice buildings, all pillars. You can never find the entrance." } },
        { City.Look.Shophouses, new[] { "My great-grandfather sold rope in one of these shophouses. Now they sell candles that smell of rope.", "Mind the step on the five-foot way. Each shop has its own idea of level." } }, { City.Look.Market, new[] { "Come at closing time, the fruit is half price. Come at opening, the gossip is fresh.", "At the market you don't ask if it's good. You ask who it's good for." } },
        { City.Look.Harbour, new[] { "Count the ships out there. My record is sixty-one.", "When the wind turns you smell the sea. When it doesn't, you smell the satay." } }, { City.Look.Waterfront, new[] { "Everybody takes the same picture from here. I've got it too.", "They light everything up at eight. The children count down like New Year." } },
        { City.Look.Estate, new[] { "Here the neighbours ask where you're going. After ten years you miss it when they don't.", "The lift now stops on every floor. We held a small party.", "Third floor hangs out red, white and red shirts. Every week. I think it's on purpose." } }, { City.Look.Condo, new[] { "They have a pool, a gym and a barbecue pit. You see anybody there? Never.", "The guard at the condo knows my dog's name. Not mine." } },
        { City.Look.Port, new[] { "One of those cranes lifts more in a minute than I did in my life.", "The containers go all the way round the world. I get as far as the bus stop." } }, { City.Look.Workshops, new[] { "If it has an engine, somebody here can fix it. If it doesn't, also.", "The best coffee in town is behind a gearbox shop. I'm not saying which." } },
        { City.Look.Terraces, new[] { "Quiet street. The loudest thing is the bird man at number twelve.", "Everybody here has a mango tree, and everybody has too many mangoes." } }, { City.Look.Business, new[] { "Half of these offices moved in last year. The other half are still unpacking.", "They call it a business park. I looked. There's one tree." } },
        { City.Look.Hills, new[] { "Up here you hear monkeys in the morning. They also know where you keep the bread.", "My lungs like the hill. My legs have written a complaint." } },
    };
    static readonly string[] police = { "There's police everywhere today. Something happened?", "They stopped my bus just now, looked at everybody and left. Not a word.", "You hear the sirens? My auntie already has three theories." };
    static readonly string[] crash = { "People here drive like the green light is personal.", "Look right, then left, then right again. Then still wait for the taxi." };

    public static readonly string[] rude = { "What do you want?", "I've got nothing to say to you.", "You again?", "Go and bother somebody else.", "Not in the mood, okay?" };
    public static readonly string[] busy = { "Not now, please!", "Can't talk, sorry!", "I have to get out of here!" };
    public static readonly string[] bye = { "See you around.", "Okay, take care ah.", "Bye bye.", "Go safely.", "All right, I must go." };
    public static readonly string[] directions = { "Ah, that one I know.", "Easy.", "You're nearly there.", "Everybody asks me that.", "I just came from there." };

    static string last; static readonly List<string> bag = new List<string>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { last = null; bag.Clear(); }
    public static T Of<T>(T[] a) => a[Random.Range(0, a.Length)];
    public static string Small(Human h)
    {
        bag.Clear(); void Add(string[] a, int times = 1) { for (int i = 0; i < times; i++) bag.Add(a[Random.Range(0, a.Length)]); }
        float hr = DayNight.Hours; Add(general, 3); Add(hr < 5f || hr >= 21.5f ? night : hr < 10.5f ? morning : hr < 14.5f ? noon : evening, 2); if (DayNight.Rain01 > 0.15f) Add(rain, 4); else if (DayNight.SunElevation > 35f && DayNight.Cloud < 0.6f) Add(hot, 2);
        switch (h.Role) { case Human.Folk.Office: Add(office, 4); break; case Human.Folk.Student: Add(student, 5); break; case Human.Folk.Builder: Add(builder, 6); break; case Human.Folk.Elderly: Add(elderly, 5); break; case Human.Folk.Cleaner: Add(cleaner, 5); break; case Human.Folk.Rider: Add(rider, 6); break; case Human.Folk.Jogger: Add(jogger, 7); break; case Human.Folk.Tourist: Add(tourist, 7); break; }
        if (City.Blocks != null && places.TryGetValue(City.AreaAt(h.transform.position).look, out var pl)) Add(pl, 2); if (Crime.Stars > 0) Add(police, 2); if (Random.value < 0.2f) Add(crash);
        for (int k = 0; k < 6; k++) { string s = bag[Random.Range(0, bag.Count)]; if (s == last) continue; last = s; return s; } return bag[0];
    }
}
