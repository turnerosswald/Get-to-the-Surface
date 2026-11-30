using System.Collections.Generic;

// All NPC dialogue lives here so it is easy to rewrite.
// intro = lines played the first time you walk up (advance automatically, or press E).
// again = one line picked in order each time you come back after hearing the intro.
// extra = lines you only hear by pressing Enter next to them.  bye = shouted after you as you leave.
// voice = 0 soft, 1 gruff, 2 nasal, 3 bubbly.  pitch = 1 is normal.
public static class NpcLore
{
    public class Entry
    {
        public string name;
        public int voice;
        public float pitch;
        public string[] intro;
        public string[] again;
        public string[] extra;   // v6: only heard by pressing Enter
        public string[] bye;     // v6: shouted after you as you leave (the annoying ones)
    }

    public static readonly Dictionary<string, Entry> All = new Dictionary<string, Entry>
    {
        ["cinder"] = new Entry
        {
            name = "Cinder", voice = 3, pitch = 1.6f,
            intro = new[]
            {
                "Oh! Another elemental! You fell ALL the way down to the Core, huh?",
                "No legs for walking, huh? Same. Hold SPACE, point the mouse at a ledge, let go - your arms fly.",
                "Now the fun part: press SPACE again whenever YOU want, and the magnet yanks you to your arms.",
                "Let them land up on a ledge first. Further away, bigger yank. R brings them back for free.",
                "Press 2 to throw all four limbs - stronger! But no legs means you're a ball. Balls roll. Off ledges.",
                "Down here at the Core you're light as ash. The higher you go, the heavier you get. Physics!",
                "No campfires, no second chances. This floor is the bottom of the world - fall, and you climb again.",
                "Everything down here melts eventually. You look... stubborn. Go on, then.",
            },
            again = new[]
            {
                "Still here? The lava's warm, but it's not THAT warm.",
                "Up is that way. The way with less fire.",
            },
            extra = new[]
            {
                "Funny thing. The day you landed here, something fell past the sinkhole first. Fast. From way above the sky.",
                "Down here everything melts. Lava walls, lava drips, lava lake. Don't touch the orange.",
                "Old story says a rock once flew PAST the sky. In a metal thing. With fire coming out the bottom.",
                "Arms are fine. All four limbs pull way harder. Just... don't sit still without legs.",
            },
        },
        ["pip"] = new Entry
        {
            name = "Pip", voice = 2, pitch = 1.9f,
            intro = new[]
            {
                "Shh! I'm listening to the crystals. They hum when someone climbs.",
                "See the crack in the ceiling? Water's been squeezing through it for a thousand years.",
                "If water can do it, a rock can. Probably. I'm a crystal, not a geologist.",
                "Oh - and don't fly up through the ledges with the teeth underneath. Ouch. Go around.",
            },
            again = new[]
            {
                "The crystals are humming louder. That's you, you know.",
                "Squeeze through the crack. Like the water does.",
            },
            extra = new[]
            {
                "The crystals hum louder when you point at the sky. Something up there is humming back.",
                "Someone built a hollow metal mountain at the top of the world. The crystals told me. Probably.",
            },
        },
        ["flint1"] = new Entry
        {
            name = "Flint", voice = 1, pitch = 0.85f,
            intro = new[]
            {
                "...You. You're ALIVE? After falling from the TOP?",
                "I'm sorry. I'm so sorry. They only took you up there because the ship needed your magnet.",
                "You opened the hatch, and Dad... Dad just pushed. Like you were a rock. You ARE a rock, but...",
                "Then the doctor locked the ship from her lab. Nobody could get in. They stayed up there, waiting.",
                "I came down to find you. I didn't think there'd be anything left.",
            },
            again = new[]
            {
                "Mind the waterfall. It'll shove you right back down.",
                "Keep going. I'll... catch up. Maybe.",
                "Don't make me say sorry twice.",
            },
            extra = new[]
            {
                "They knew about the black hole for months. They just never told us.",
                "Mom said 'he's the chosen one, it's an honour.' Then she let Dad do it.",
                "If you find the doctor's hidey-hole in the cliff, ask her why she built it for YOU.",
            },
        },
        ["archivist"] = new Entry
        {
            name = "The Archivist", voice = 1, pitch = 0.6f,
            intro = new[]
            {
                "VISITOR. THE ARCHIVE HAS NOT LOGGED A VISITOR IN 4,113 YEARS.",
                "THE PEOPLE WHO BUILT THIS CITY CLIMBED UP. THEY DID NOT COME BACK DOWN.",
                "RECORD: THEY LEFT IN A HURRY. RECORD: SOMETHING ABOVE WAS DIGGING.",
                "I WILL ADD YOU TO THE RECORD. NAME: ROCK. STATUS: STUBBORN.",
            },
            again = new[]
            {
                "ARCHIVE UPDATED. FALLS: MANY.",
                "THE ICE ABOVE IS OLDER THAN I AM. BE POLITE TO IT.",
            },
            extra = new[]
            {
                "The runes speak of one seat and one stone. Three tried to cheat the count. The runes are rarely kind.",
                "The tablets speak of a 'sky-vessel' waiting above the last cloud. Pull the lever, read the runes.",
                "The vessel's pilot seat is rock-sized. I have measured. Many times. Out of jealousy.",
            },
        },
        ["flopsworth"] = new Entry
        {
            name = "Sir Flopsworth", voice = 0, pitch = 0.75f,
            intro = new[]
            {
                "Good heavens, a pebble with ambition! Sir Reginald Flopsworth of the Glacier, at your service.",
                "Mind the icicles, old bean. They drop the moment you stroll beneath them - and they do NOT bounce off.",
                "The ice is frightfully slippery. Land on the snowy ledges if you value your dignity.",
                "The sea is just above. I'd escort you, but I've misplaced my enthusiasm.",
            },
            again = new[]
            {
                "Splendid falling form, I must say.",
                "Snow grips. Ice doesn't. Words to live by.",
            },
            extra = new[]
            {
                "Between us, old bean: a doctor in the surface cliff keeps a rocket. A ROCKET. Scandalous.",
                "Icicles, sea, sky, rocket. In that order, if you're keen on surviving.",
            },
        },
        ["flint2"] = new Entry
        {
            name = "Flint", voice = 1, pitch = 0.85f,
            intro = new[]
            {
                "...You're still going. Of course you are.",
                "I went back up once, to check on them. The air near the top is so thin. I couldn't stay.",
                "They were banging on the hatch. It wouldn't open. Not for them.",
            },
            again = new[]
            {
                "Go on. Don't wait for me.",
                "Don't look down. That's the whole advice.",
                "Breathe while you can, up there.",
            },
            extra = new[]
            {
                "The sky's getting darker every day. You've noticed, right?",
                "The surface isn't the end. There's a sign that says it is. The sign is lying.",
            },
        },
        ["shell"] = new Entry
        {
            name = "Old Shell", voice = 0, pitch = 0.55f,
            intro = new[]
            {
                "Mmm. Another rock. Sinking is easy for us. Going up... less so.",
                "The water holds you gently. Down here you can launch as often as you like. Slowly. Like me.",
                "Bubbles rise from the vents. Ride them. They always know the way up.",
                "And mind your breath, little rock. When your bubbles come out fast and big... swim for the vents, or up.",
                "There's a hole where the river falls in. Above it... the world. I hear it's loud.",
            },
            again = new[]
            {
                "Slowly. Slowly.",
                "Ride the bubbles.",
            },
            extra = new[]
            {
                "Four rocks swam past me, going up. One was being carried like luggage. The big one kept saying 'it's ours now'.",
                "Long ago a shiny thing fell into the sea from very high. It had a doctor's name on it. Marrow.",
                "Breathe at the vents. Then up the sinkhole. Then... up. Always up.",
            },
        },
        ["pebble"] = new Entry
        {
            name = "Pebble", voice = 3, pitch = 2.1f,
            intro = new[]
            {
                "!!! YOU'RE BACK!! Everyone said you fell down the big hole!",
                "Mom made a rock cake. It's a rock. We all just sit around it.",
                "Wait... why are you looking UP? There's a sign and everything! You WON!",
                "...You're going to keep climbing, aren't you. Bring me back a cloud!",
            },
            again = new[]
            {
                "Did you get my cloud yet?",
                "The scientist in the mountain has a ROCKET. Don't tell anyone. Oops.",
            },
            extra = new[]
            {
                "Your mom came by! She said you went on a trip. A long one. Down. She was smiling weird.",
                "My cousin says there's a rocket ship above the clouds! He also says he can fly. He can't.",
                "Okay okay the sign says you won but my mom says there's MORE. Look up. Look UP!",
            },
        },
        ["marrow"] = new Entry
        {
            name = "Dr. Marrow", voice = 2, pitch = 1.2f,
            intro = new[]
            {
                "Gah! Don't touch the sample! ...Oh. It's YOU. You're alive?!",
                "Sit. You deserve the whole truth. There's a black hole coming. It's already eating the stars.",
                "I built one ship, for one passenger. It's keyed to the strongest magnet on this planet. Yours. You're the 'chosen one', I suppose.",
                "I told your family. That was my mistake. They knew they couldn't open it without you.",
                "So they carried you up there. You opened the hatch. And your father threw you off the edge of the sky.",
                "I saw it on my monitors. I locked the ship from here. Nobody else gets in. Ever.",
                "They wouldn't come down. They waited by the hatch. The air up there is so thin... I'm sorry.",
                "The lock still listens for your magnet. Go. Before the dark gets here.",
            },
            again = new[]
            {
                "The rocket's at the very top. You can't miss it. Well, you can. Please don't.",
                "If you see my coffee mug up there, it's mine.",
                "Read the terminal. The plans are all there.",
            },
            extra = new[]
            {
                "Your mother asked if the seat could be 'adjusted'. I said no. She smiled. I didn't like the smile.",
                "Press the button by the door if you want to feel light. Don't press it twice. Okay, press it twice.",
                "Did you feel it get heavier on the way up? And lighter above the clouds? That's planets for you.",
            },
        },
        ["gale"] = new Entry
        {
            name = "Pilot Gale", voice = 2, pitch = 1.4f,
            intro = new[]
            {
                "Pilot Gale, cloud elemental. Nothing climbs this high. Except you. And the ones who carried you up here, last time.",
                "Four rocks went up. One came down. Much, much faster.",
                "Wind blows left, wind blows right. Watch the streaks and throw WITH it.",
                "The air gets thin near the top. Your breath shows it. Don't hang around.",
            },
            again = new[]
            {
                "Goggles on. Chin up.",
                "Ride the wind, rock.",
                "The grey storm clouds come and go.",
            },
            extra = new[]
            {
                "The three who stayed kept hitting the hatch. Then they stopped.",
                "The sky's eating itself, kid. Go while there's a sky.",
            },
        },
        ["flint3"] = new Entry
        {
            name = "Flint", voice = 1, pitch = 0.85f,
            intro = new[]
            {
                "...You made it.",
                "I found them like this. The air ran out while they waited for the hatch to open.",
                "Go. The ship will open for you. It always would have.",
            },
            again = new[]
            {
                "Go. I'll stay with them a while.",
            },
            extra = new[]
            {
                "Mom's hand is still on the hatch. Even now.",
                "Dad kept saying 'it's ours'. It was never ours.",
            },
        },

        // ---------------- v6: the annoying ones on the fastest way up
        ["chip"] = new Entry
        {
            name = "Chip", voice = 3, pitch = 2.3f,
            intro = new[]
            {
                "HI! I'm Chip! Are you climbing? I'm climbing! Well, I'm standing. Are we there yet?",
                "Are we there yet?",
                "How about now?",
                "My big brother says there's a ROCKET at the top. Can I come? Can I? Can I?",
            },
            again = new[] { "Are we there yet?", "You're still here!", "I timed you. You're slow." },
            extra = new[] { "Do you think the rocket has snacks?", "If you get the rocket, honk twice!", "I can count to lava. One, two, lava." },
            bye = new[] { "BYE! ARE WE THERE YET?", "WAIT FOR MEEE", "YOU'RE GOING THE WRONG WAY! jk" },
        },
        ["chip2"] = new Entry
        {
            name = "Chip", voice = 3, pitch = 2.3f,
            intro = new[]
            {
                "SURPRISE! I took the shortcut! There isn't one. I just climbed faster.",
                "Are we there yet? We're SO close. I can smell the rocket.",
            },
            again = new[] { "Race you!", "Are we there NOW?" },
            extra = new[] { "Rockets smell like burnt toast. I made that up.", "Last one to the launch pad is a sedimentary rock!" },
            bye = new[] { "CHEATER!", "I'M TELLING!", "honk honk" },
        },
        ["gravelle"] = new Entry
        {
            name = "Gravelle", voice = 2, pitch = 1.5f,
            intro = new[]
            {
                "Oh. My. Pebbles. You're THE rock. Everyone's talking about you. Mostly about your falls.",
                "Did you hear? The doctor up top built a ROCKET. And she didn't invite ANYONE. Rude.",
                "Anyway, I didn't tell you that. You heard it from the walls.",
            },
            again = new[] { "Fell again, did we?", "I'm not gossiping. I'm informing.", "Ugh, your limbs are all over the place, darling." },
            extra = new[] { "Word is the rocket only seats one. Just saying.", "Pip talks to crystals. Crystals talk to ME." },
            bye = new[] { "I'll tell everyone you said hi!", "Don't fall! (do fall, it's funny)", "Byeee~" },
        },
        ["gravelle2"] = new Entry
        {
            name = "Gravelle", voice = 2, pitch = 1.5f,
            intro = new[]
            {
                "You again! The clouds are TALKING. They say the rocket's warmed up. For YOU.",
                "Don't look down. Everyone's watching. Okay, three people. And a bird.",
            },
            again = new[] { "Scandalous height you're at.", "Keep going, I need a good story." },
            extra = new[] { "If you DON'T take the rocket, can I?", "Flint cried when he heard. Don't tell him I told you." },
            bye = new[] { "Kisses!", "Wave at the bird for me!" },
        },
        ["mica"] = new Entry
        {
            name = "Mica", voice = 3, pitch = 1.8f,
            intro = new[]
            {
                "Hey guys, Mica here! Today I'm streaming a rock climbing a cave. Say hi, rock!",
                "Smash that like crystal! Follow me for more... standing on ledges.",
                "Chat says there's a secret rocket at the top. Chat also says I'm pretty. Chat's never wrong.",
            },
            again = new[] { "Chat says you're doing great. One person. It's my mom.", "Don't block my shot!" },
            extra = new[] { "Sponsored by... nobody. Yet.", "If you get to the rocket, mention me in your victory speech." },
            bye = new[] { "Don't forget to subscribe!", "Chat's sad you left!", "Ugh, that fall was so content." },
        },
        ["rubble"] = new Entry
        {
            name = "Rubble", voice = 1, pitch = 0.7f,
            intro = new[]
            {
                "Oh great. Another climber. You'll knock icicles on everyone. Every time. Every single time.",
                "In MY day we didn't fling our arms around. We just sat. For ten thousand years. Peacefully.",
                "And now some doctor's building a ROCKET up there. Loud. Smelly. Unnecessary.",
            },
            again = new[] { "Still here? Typical.", "Quit throwing your arms at me.", "Back in my day, falling built character." },
            extra = new[] { "Your family came through here, you know. Knocked icicles on me. Didn't even apologise. Typical.", "My back hurts. I'm a rock. My whole body is back.", "Rocket this, rocket that. Nobody asks about my erosion." },
            bye = new[] { "Good riddance!", "And STAY gone!", "Don't let the cave hit you on the way out." },
        },
        ["slate"] = new Entry
        {
            name = "Slate", voice = 0, pitch = 1.0f,
            intro = new[]
            {
                "Welcome, welcome! Slate's Scenic Ascent Tours! On your left: water. On your right: also water.",
                "Please keep your limbs inside the... no? You throw them? Unusual, but okay.",
                "Final stop on the tour: the surface! There is no further stop. Certainly no secret rocket. Ahem.",
            },
            again = new[] { "Tour group, this way! You're the group.", "Tips are appreciated. Pebbles accepted." },
            extra = new[] { "Last tour group was four rocks in a hurry. One of them looked kidnapped. Never tipped. Hmm.", "Fine. There IS a rocket. It's a premium tour stop. Ten pebbles.", "Up the sinkhole, past the sign, then keep going. Don't tell my manager." },
            bye = new[] { "Rate your tour five stars!", "You're leaving the tour route!", "No refunds!" },
        },

        // ---------------- v7: helpers - short, practical tips where each new thing first shows up
        ["ash"] = new Entry
        {
            name = "Ash", voice = 0, pitch = 1.1f,
            intro = new[]
            {
                "Psst. New here? Arms (1): charge, throw, pull. Then in the air TAP Space - a second throw with the same power.",
                "All four (2) pull harder, once per jump. But the charge swings up and down. Let go right at the top, or it's weak.",
                "Let your arms LAND on a ledge before you pull. Further away = stronger pull.",
            },
            again = new[]
            {
                "Two arm throws per jump. One big all-four throw. Then you land.",
                "R takes your limbs back for free.",
            },
            extra = new[]
            {
                "The orange walls down here are lava. Touch them and you melt. Stay in the middle.",
                "Standing still in the Core makes you melt a bit. Keep moving.",
            },
        },
        ["tuff"] = new Entry
        {
            name = "Tuff", voice = 1, pitch = 0.9f,
            intro = new[]
            {
                "Careful. Falling into the lava lake is the end of you. Coming UP through it from the Core is fine. Don't ask.",
                "The blobs that jump out of the lake glow first. Wait for the glow, then go.",
                "The rafts in the middle sink when you stand on them. Into lava. You see the problem.",
            },
            again = new[]
            {
                "Glow means go... AFTER it goes.",
                "Don't stand on the sinking rafts.",
            },
            extra = new[]
            {
                "The teeth under the ledges above are sharp. Don't fly up through them - go around.",
                "If you keep dying, Esc has assists. Nobody's watching. Except me.",
            },
        },
        ["quartz"] = new Entry
        {
            name = "Quartz", voice = 3, pitch = 1.6f,
            intro = new[]
            {
                "Made it past the sign, huh? Most rocks stop there. The clouds up here are hard to see - get close and they light up.",
                "The wind streaks show which way it blows. Throw WITH it.",
                "Gravity gets lighter the higher you go. But so does the air - near the top, you can run out of breath.",
            },
            again = new[]
            {
                "Faint cloud? Get closer.",
                "Wind's your friend up here. Mostly.",
            },
            extra = new[]
            {
                "The storm clouds blink. Count to three and they're back.",
                "If you die a lot, Settings > After a death > Last ledge. It's already on. You're welcome.",
            },
        },
    };
}
