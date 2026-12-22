using System;
using System.Collections.Generic;
using System.Text;

namespace ProtogenDocking;

/// <summary>
/// Control's dialogue. A call ("approved", "slow", ...) has several templates, and a template is put together from
/// parts, so the same call comes out many ways:
///   {ship} {control} {station} {pad} {speed} {final} {range}  filled in from your own docking;
///   &lt;part&gt;   one of that part's wordings (&lt;Part&gt; = with a capital, to start a sentence);
///   &lt;part?&gt;  the same, but left out half the time.
/// {pad} is the berth name Control assigns (ControlBerths), not the connector block's name.
/// A key with a colon ("docked:rough") is the same call in a certain situation. ControlTalk does the picking.
/// </summary>
public static class ControlPhrases
{
    // ------------------------------------------------------------------ standard: working radio talk of the Expanse

    public static readonly Dictionary<string, string[]> Standard = new Dictionary<string, string[]>
    {
        // ---- you
        ["request"] = new[]
        {
            "{control}, {ship}, {range} out, requesting docking.",
            "{control}, this is {ship}. <Reqdock>.",
            "{control}, {ship}, inbound at {range}. <Reqdock>.",
            "{control}, {ship}. We're {range} out and looking for a berth.",
            "{ship} to {control}. <Reqdock>, {range} out.",
            "{control}, {ship} on approach. <Reqdock>.",
            "Hailing {control}. This is {ship}, {range} out. <Reqdock>.",
        },
        ["ack:approved"] = new[]
        {
            "{pad}, under {speed} m/s inside 100 m. {ship}.",
            "<Ack>, {pad}. {speed} inside a hundred. {ship}.",
            "<Ack>, heading for {pad}. {ship}.",
            "{pad}, <ack2>. {ship} inbound.",
        },
        ["ack:newpad"] = new[]
        {
            "<Ack>, switching to {pad}. {ship}.",
            "{pad} instead, <ack2>. {ship}.",
            "<Ack>, coming around for {pad}.",
        },
        ["ack:slow"] = new[]
        {
            "<Ack>, slowing down.",
            "<Ack>, bringing it down. {ship}.",
            "Braking. {ship}.",
            "<Ack>, easing off.",
        },
        ["ack:goaround"] = new[]
        {
            "<Ack>, backing out. {ship}.",
            "Going around. {ship}.",
            "<Ack>, we'll line it up again.",
            "<Ack>, resetting the approach. {ship}.",
        },
        ["depart"] = new[]
        {
            "{control}, {ship}, <reqgo>.",
            "{control}, {ship} at {pad}, <reqgo>.",
            "{control}, {ship}. <Sealed>, <reqgo>.",
            "{control}, this is {ship}. <Sealed>. <Reqgo>.",
            "{ship} to {control}. <Reqgo>.",
        },
        ["ack:departok"] = new[]
        {
            "<Ack>. {ship}, releasing clamps.",
            "<Ack>, thanks for the berth. {ship}.",
            "Cleared to depart, <ack2>. {ship}.",
            "<Ack>, thrusters only until we're clear. {ship}.",
        },

        // ---- Control
        ["approved"] = new[]
        {
            "{ship}, {control}. <Seeyou>. Docking approved, {pad}. <Limit>.",
            "{ship}, you're approved for {pad}. <Limit>. <drive?>",
            "{ship}, {control}, <ack2>. {pad} is yours. <Limit>.",
            "{control} to {ship}. Proceed to {pad}. <Limit>. <drive?>",
            "{ship}, {control}. <Seeyou>. Make for {pad}. <Limit>.",
            "{ship}, <ack2>. We're putting you at {pad}. <Limit>.",
            "{ship}, {control}. <Transponder>. {pad} is open for you. <Limit>.",
        },
        ["approved:back"] = new[]
        {
            "{ship}, {control}. Back again? {pad} is open. <Limit>.",
            "Welcome back, {ship}. {pad} this time. <Limit>.",
            "{ship}, {control}. Good to see you again. Take {pad}. <Limit>.",
            "{ship}, {control}. You know the way. {pad}. <Limit>.",
        },
        ["continue"] = new[]
        {
            "{ship}, nothing's changed. Continue to {pad}.",
            "{ship}, <ack2>, we heard you the first time. {pad}.",
            "{ship}, {pad} is still yours. Keep coming.",
            "Still holding {pad} for you, {ship}.",
        },
        ["newpad"] = new[]
        {
            "{ship}, change of plan. Proceed to {pad}.",
            "{ship}, {control}. We're moving you to {pad}. <sorry?>",
            "{ship}, correction to your berth: {pad}.",
            "{ship}, new berth for you, {pad}. <sorry?>",
        },
        ["noberth"] = new[]
        {
            "{ship}, {control}. Nothing open in your size. Hold where you are.",
            "{ship}, {control}. Every berth is taken. Hold off and call again.",
            "Negative, {ship}. No berth free. Match with us and wait.",
            "{ship}, {control}. Docks are full. Stand by, we'll need a minute.",
        },
        ["cleared"] = new[]
        {
            "{ship}, <lined>. Cleared to dock, {final} m/s or less.",
            "{ship}, <lined>. {pad} is ready for you.",
            "<Lined>, {ship}. Cleared to dock. <gentle?>",
            "{ship}, you're cleared for contact at {pad}. <gentle?>",
            "{ship}, clamps are standing by at {pad}. Cleared to dock.",
            "{ship}, cleared to dock. {final} m/s on contact, please.",
        },
        ["cleared:fixed"] = new[]
        {
            "Much better, {ship}. Cleared to dock.",
            "There you go, {ship}. Cleared to dock, {final} m/s or less.",
            "{ship}, that's more like it. {pad} is ready for you.",
            "{ship}, now you've got it. Cleared to dock. <gentle?>",
        },
        ["slow"] = new[]
        {
            "{ship}, reduce speed.",
            "{ship}, you're coming in hot. <Slower>.",
            "{ship}, watch your closing speed. <Slower>.",
            "Speed, {ship}. <Slower>.",
            "{ship}, that's too fast for the docks. <Slower>.",
            "{ship}, <slower>. You're over the limit.",
        },
        ["slow:again"] = new[]
        {
            "{ship}, speed, again. <Slower>. <hull?>",
            "{ship}, I'm not asking. <Slower>.",
            "{ship}, second warning on your speed. <Slower>.",
            "Too fast again, {ship}. <Hull>",
            "{ship}, this is a dock, not a slingshot run. <Slower>.",
        },
        ["goaround"] = new[]
        {
            "{ship}, you've overshot. <Again>.",
            "{ship}, break off. You're past the berth. <Again>.",
            "{ship}, abort, abort. <Again>.",
            "Wave off, {ship}. <Again>.",
            "{ship}, you slid past it. <Again>.",
        },
        ["goaround:again"] = new[]
        {
            "{ship}, missed it again. Take your time and reset.",
            "Wave off, {ship}. <Again>. No rush, the berth isn't going anywhere.",
            "{ship}, that's another miss. <Again>, slower this time.",
            "{ship}, overshot again. Let the docking computer help if you've got one.",
        },
        ["docked"] = new[]
        {
            "{ship}, <seal> at {pad}. Welcome to {station}.",
            "{ship}, <seal>. Welcome to {station}.",
            "<Seal>, {ship}. <Settle>",
            "Contact. <Seal>. Welcome in, {ship}.",
            "All green, {ship}. <Seal> at {pad}. <settle?>",
        },
        ["docked:clean"] = new[]
        {
            "Textbook, {ship}. <Seal>. Welcome to {station}.",
            "{ship}, <seal>. Nice flying.",
            "{ship}, barely felt that. <Seal> at {pad}.",
            "Clean as they come, {ship}. <Seal>. <settle?>",
        },
        ["docked:rough"] = new[]
        {
            "{ship}, <seal>. We'll call that a landing.",
            "Got there in the end, {ship}. <Seal>. Welcome to {station}.",
            "{ship}, <seal>. Our paint will recover.",
            "Finally. <Seal>, {ship}. <settle?>",
        },
        ["docked:back"] = new[]
        {
            "<Seal>, {ship}. Welcome back to {station}.",
            "{ship}, <seal>. Good to have you back.",
            "Welcome back, {ship}. <Seal> at {pad}.",
        },
        ["departok"] = new[]
        {
            "{ship}, {control}. You're cleared to depart. <Outlimit>.",
            "{ship}, <ack2>. Clamps are yours to release. <Outlimit>.",
            "{ship}, cleared to undock. <Outlimit>. <drive?>",
            "{ship}, {control}. <Wayout>. Release when ready.",
            "<Wayout>, {ship}. Release when ready, <outlimit>.",
        },
        ["departok:soon"] = new[]
        {
            "Leaving already, {ship}? You're cleared to depart. <Outlimit>.",
            "That was quick, {ship}. Cleared to undock, <outlimit>.",
            "{ship}, short visit. <Wayout>. Release when ready.",
        },
        ["clear"] = new[]
        {
            "{ship}, you're clear of the clamps. <Bye>",
            "That's you clear, {ship}. <Bye>",
            "Clean release, {ship}. <Bye>",
            "{ship}, we show you clear of {station}. <Bye>",
            "You're free and clear, {ship}. <Bye>",
        },
        ["undocked"] = new[]
        {
            "{ship}, {control}. You released without clearance. Call it in next time.",
            "{ship}, we show you off the clamps. A call would've been nice. <Bye>",
            "{ship}, unscheduled departure logged. <Bye>",
            "{ship}, {control}. Next time, ask first. <Bye>",
        },
        ["lost"] = new[]
        {
            "{ship}, {control}. We've lost you on approach. Call again when you're inbound.",
            "{ship}, you've dropped off our scope. Approach cancelled.",
            "{ship}, do you copy? We're releasing your berth. Call again when you're ready.",
        },
        ["leaving"] = new[]
        {
            "{ship}, {control}. You're leaving our space. Releasing your berth.",
            "{ship}, looks like you've changed your mind. Approach cancelled. <Bye>",
            "{ship}, you're heading out. We'll give the berth to someone else.",
        },
    };

    public static readonly Dictionary<string, string[]> StandardParts = new Dictionary<string, string[]>
    {
        ["ack"] = new[] { "copy", "copy that", "roger", "understood", "acknowledged", "roger that" },
        ["ack2"] = new[] { "copy", "roger", "confirmed", "understood" }, // these follow a comma
        ["reqdock"] = new[] { "requesting docking", "requesting a berth", "request permission to dock", "requesting docking clearance", "looking to dock" },
        ["reqgo"] = new[] { "requesting departure", "ready to depart", "requesting clearance to undock", "ready to cast off", "request permission to depart" },
        ["sealed"] = new[] { "airlock's sealed", "hatches closed", "we're sealed up", "all aboard and buttoned up", "reactor's warm" },
        ["seeyou"] = new[] { "we have you", "we see you", "we have you on scope", "got you on approach", "reading you loud and clear" },
        ["transponder"] = new[] { "transponder checks out", "your transponder reads clean", "we have your transponder" },
        ["limit"] = new[]
        {
            "{speed} m/s inside 100 m", "hold it to {speed} m/s inside 100 m", "no more than {speed} m/s inside 100 m",
            "keep it under {speed} m/s inside 100 m", "speed limit's {speed} m/s inside 100 m",
        },
        ["outlimit"] = new[]
        {
            "{speed} m/s until you're 100 m out", "keep it to {speed} m/s for the first 100 m", "no more than {speed} m/s until 100 m",
        },
        ["drive"] = new[]
        {
            "Keep your drive cold near the docks.", "Teakettle only near the docks.", "Mind your drive plume.", "Thrusters only, close in.",
            "Keep that plume off our hull.",
        },
        ["sorry"] = new[] { "Sorry about that.", "Sorry for the runaround.", "Don't ask." },
        ["lined"] = new[] { "you're lined up", "you're on the line", "alignment's good", "looking good", "you're right down the middle" },
        ["gentle"] = new[] { "Nice and easy.", "Gently, please.", "Let the clamps do the work.", "{final} m/s or less." },
        ["slower"] = new[] { "slow down", "bring it down", "ease off", "brake now", "back it off" },
        ["hull"] = new[] { "That's our hull you're aiming at.", "There are people behind that wall.", "You break it, you pay for it." },
        ["again"] = new[] { "back out and line up again", "back off and try again", "go around", "reset and come in again" },
        ["seal"] = new[] { "good seal", "clamps engaged", "hard dock confirmed", "we show a good seal", "clamps locked, seal's holding" },
        ["settle"] = new[] { "Make yourselves at home.", "Mind your step at the lock.", "Mag boots on if you need them.", "Enjoy your stay." },
        ["wayout"] = new[] { "you're clear to go", "your way out is open", "nothing in your way", "cleared for departure" },
        ["bye"] = new[] { "Safe flying.", "Fly safe.", "Safe travels.", "Good burn.", "See you next time.", "Watch yourself out there." },
    };

    /// <summary>Extra wordings where Mars runs the docks: clipped and military.</summary>
    public static readonly Dictionary<string, string[]> Mars = new Dictionary<string, string[]>
    {
        ["approved"] = new[]
        {
            "{ship}, {control}. Identity confirmed. Proceed to {pad}. <Limit>.",
            "{ship}, {control}. You are authorized for {pad}. <Limit>. Do not deviate.",
        },
        ["slow"] = new[] { "{ship}, {control}. Reduce speed immediately.", "{ship}, you are exceeding approach speed. Comply." },
        ["docked"] = new[] { "Hard dock confirmed, {ship}. You may disembark.", "{ship}, clamps engaged. Stand by for inspection, then you're free to disembark.", "{ship}, hard dock at {pad}. On time and on target." },
        ["departok"] = new[] { "{ship}, {control}. Departure authorized. <Outlimit>.", "{ship}, you are cleared to undock. <Outlimit>. Dismissed." },
        ["clear"] = new[] { "{ship}, you are clear. Good hunting.", "{ship}, {control}. Clear of clamps. Mars thanks you for the visit." },
    };

    /// <summary>Extra wordings where Earth runs the docks: polite and full of procedure.</summary>
    public static readonly Dictionary<string, string[]> Earth = new Dictionary<string, string[]>
    {
        ["approved"] = new[]
        {
            "{ship}, {control}. Your docking request is approved, {pad}. <Limit>. Thank you for your patience.",
            "Good day, {ship}. You're registered for {pad}. <Limit>.",
        },
        ["slow"] = new[] { "{ship}, please observe the posted approach speed.", "{ship}, {control}. You're in violation of the speed limit. Slow down, please." },
        ["docked"] = new[] { "{ship}, docking complete. Have your customs forms ready.", "{ship}, seal confirmed at {pad}. The United Nations welcomes you to {station}.", "{ship}, seal confirmed. Please have your ID ready at the lock." },
        ["departok"] = new[] { "{ship}, {control}. Your departure is logged and approved. <Outlimit>.", "{ship}, paperwork's in order. Cleared to undock, <outlimit>." },
        ["clear"] = new[] { "{ship}, you're clear. Thank you for visiting.", "{ship}, {control}. You're clear. Have a pleasant flight." },
    };

    // ------------------------------------------------------------------ Belter

    // Lang Belta mixed with English the way Belters talk to strangers: the instruction and the numbers stay readable.
    // Words checked in fan glossaries of the show's language: no "to be" (im gut = it's good), na = not, ke = question,
    // gonya = will, ando = -ing, ta = past, da = the, adjectives after nouns; to = you, mi = I, milowda = we.
    // oye hello, oyedeng goodbye, taki taki thanks, fodagut please, ko ok, pochuye hear, sasa know, kopeng friend, bosmang boss,
    // kapawu ship, seteshang station, bap door, gutegow ready, kom come, wepera wait, setop stop, fash fast, mogut better,
    // wamotim again, xiya here, kowl all, vedi see, wa koming gut welcome, fing ematim see you soon, nakangepensa stupid.

    public static readonly Dictionary<string, string[]> Belter = new Dictionary<string, string[]>
    {
        // ---- you
        ["request"] = new[]
        {
            "Oye, {control}! {ship} xiya, {range} out. <Reqdock>.",
            "{control}, {ship}. <Reqdock>, <tag>",
            "Oye, {control}. Da {ship} ando kom, {range} out. <Reqdock>.",
            "{control}, dis da {ship}. You have a berth ke?",
            "{ship} to {control}. {range} out. <Reqdock>.",
            "Oye, {control}, to pochuye ke? {ship}, {range} out. <Reqdock>.",
        },
        ["ack:approved"] = new[]
        {
            "<Ack>. {pad}, under {speed} inside a hundred. Taki taki.",
            "{pad}, mi pochuye. {ship} ando kom.",
            "<Ack>, {pad}. Taki taki, kopeng.",
        },
        ["ack:newpad"] = new[]
        {
            "<Ack>. {ship} go {pad} now.",
            "{pad}, mi pochuye.",
            "<Ack>, na problem. {pad}.",
        },
        ["ack:slow"] = new[] { "<Ack>. Slowing down.", "Ya, ya, mi pochuye.", "<Ack>. {ship} ando brake.", "Na so fash, mi pochuye." },
        ["ack:goaround"] = new[] { "<Ack>. {ship} go around.", "Mi pochuye. Once more, wamotim.", "Ya, mi ta miss it. Going around.", "<Ack>. Backing out." },
        ["depart"] = new[]
        {
            "Oye, {control}. {ship} gutegow. <Reqgo>.",
            "{control}, {ship}. <Reqgo>, <tag>",
            "{control}, {ship}. Da bap sealed, kowl gutegow. <Reqgo>.",
            "Oye, {control}, {ship} at {pad}. <Reqgo>.",
            "{control}, dis da {ship}. <Reqgo>, fodagut.",
        },
        ["ack:departok"] = new[]
        {
            "Taki taki, {control}. {ship} ando go.",
            "<Ack>. Taki taki for da berth.",
            "Mi pochuye. Oyedeng, kopeng.",
            "<Ack>. Clamps off. Oyedeng.",
        },

        // ---- Control
        ["approved"] = new[]
        {
            "Oye, {ship}. <Seeyou>. {pad} for you. <Limit>, <tag>",
            "{ship}, {control}. <Seeyou>. Kom to {pad}. <Limit>.",
            "Ko, {ship}. {pad}, im gutegow. <Limit>, <tag>",
            "Oye, {ship}! {control} xiya. You go {pad}. <Limit>.",
            "{ship}, mi pochuye. Milowda give you {pad}. <Limit>. <drive?>",
            "Ya, {ship}, kom kom. {pad} free. <Limit>, <tag>",
            "{ship}, {control}. {pad}, <tag> <Limit>. <drive?>",
        },
        ["approved:back"] = new[]
        {
            "Oye, {ship}! Back wamotim, ke? {pad} for you. <Limit>.",
            "{ship}, kopeng! Milowda sasa you. {pad}. <Limit>.",
            "Ya, {ship}, you sasa da way. {pad}. <Limit>.",
        },
        ["continue"] = new[]
        {
            "{ship}, nating change. {pad}, kom kom.",
            "Mi pochuye da first time, {ship}. {pad}.",
            "Ya, {ship}, {pad} still for you.",
        },
        ["newpad"] = new[]
        {
            "Oye, {ship}, change. You go {pad} now, <tag>",
            "{ship}, na dat one. {pad}. <sorry?>",
            "{ship}, {control}. New berth: {pad}. <sorry?>",
        },
        ["noberth"] = new[]
        {
            "{ship}, {control}. Na berth free now. Wepera, <tag>",
            "Oye, {ship}, kowl da berths taken. Wepera, call wamotim.",
            "Na, {ship}. Nating free. You wait, ya?",
        },
        ["cleared"] = new[]
        {
            "{ship}, <lined>. Clear to dock, {final} m/s or less.",
            "Oye, {ship}, <lined>. {pad} gutegow. <gentle?>",
            "{ship}, clamps gutegow at {pad}. Kom in.",
            "<Lined>, {ship}. Kom kom. <gentle?>",
            "Ya, {ship}, clear to dock. {final} m/s, <tag>",
        },
        ["cleared:fixed"] = new[]
        {
            "Mogut, {ship}, mogut! Clear to dock.",
            "Ya, dat's da way, {ship}. Kom in, {final} m/s.",
            "{ship}, now im gut. {pad} gutegow.",
        },
        ["slow"] = new[]
        {
            "Oye, {ship}! <Slower>!",
            "{ship}, na so fash. <Slower>, <tag>",
            "{ship}, you kom in hot. <Slower>.",
            "Oye, oye, {ship}, too fash! <Slower>.",
            "{ship}, da docks na racetrack. <Slower>.",
        },
        ["slow:again"] = new[]
        {
            "{ship}! Mi say <slower>! <hull?>",
            "Oye, {ship}, you na pochuye ke? <Slower>!",
            "{ship}, too fash wamotim. <Hull>",
            "Setop, {ship}! <Slower>. You fly like inyalowda.",
        },
        ["goaround"] = new[]
        {
            "{ship}, you go past da berth. <Again>.",
            "Na, na, {ship}. <Again>, <tag>",
            "Setop, {ship}. <Again>.",
            "Oye, {ship}, you ta miss it. <Again>.",
        },
        ["goaround:again"] = new[]
        {
            "{ship}, wamotim you miss. Na hurry. <Again>.",
            "Oye, {ship}, who teach you to fly, inyalowda? <Again>.",
            "{ship}, na gut. Breathe, den <again>.",
        },
        ["docked"] = new[]
        {
            "{ship}, <seal> at {pad}. <Welcome>.",
            "<Seal>, {ship}. <Welcome>.",
            "Oye, {ship}, <seal>. <settle?>",
            "Ko, {ship}. <Seal>. <Welcome>. <settle?>",
        },
        ["docked:clean"] = new[]
        {
            "Oye, {ship}, dat is flying! <Seal>. <Welcome>.",
            "{ship}, <seal>. You fly like Belta born.",
            "Gut, gut, {ship}! <Seal>. <settle?>",
        },
        ["docked:rough"] = new[]
        {
            "{ship}, <seal>. Bosmang na gonya like dat paint.",
            "Finally, {ship}. <Seal>. <Welcome>.",
            "Ko, {ship}, <seal>. Next time mogut, ya?",
        },
        ["docked:back"] = new[]
        {
            "<Seal>, {ship}. Gut to vedi you wamotim.",
            "{ship}, kopeng! <Seal>. <Welcome>.",
            "Back at {station}, {ship}. <Seal>. Gut, gut.",
            "Oye, {ship}, back wamotim! <Seal>.",
        },
        ["departok"] = new[]
        {
            "Ko, {ship}. Clear to go. <Outlimit>.",
            "{ship}, {control}. Clamps for you. <Outlimit>, <tag>",
            "Ya, {ship}, go go. <Outlimit>. <drive?>",
            "{ship}, mi pochuye. Way out im clear. Release when gutegow.",
        },
        ["departok:soon"] = new[]
        {
            "You go already, {ship}? Ko. <Outlimit>.",
            "Oye, {ship}, you just kom! Ya, clear to go. <Outlimit>.",
        },
        ["clear"] = new[]
        {
            "{ship}, you clear. <Bye>",
            "Clamps off, {ship}. <Bye>",
            "Kowl clear, {ship}. <Bye>",
            "Oye, {ship}, clear of {station}. <Bye>",
        },
        ["undocked"] = new[]
        {
            "Oye, {ship}! You go and na say nating? <Bye>",
            "{ship}, {control}. Next time you ask first, <tag>",
            "{ship}, milowda vedi you go. Call next time, ya?",
        },
        ["lost"] = new[]
        {
            "{ship}, {control}. Milowda na vedi you. Call wamotim.",
            "Oye, {ship}, to pochuye ke? Berth go to da next one.",
            "{ship}, you gone from da scope. Call when you kom back.",
        },
        ["leaving"] = new[]
        {
            "{ship}, you ando go away. Na dock today, ya? <Bye>",
            "Oye, {ship}, wrong way! Ko, da berth go to da next one.",
            "{ship}, {control}. You leave da space. Approach done. <Bye>",
        },
    };

    public static readonly Dictionary<string, string[]> BelterParts = new Dictionary<string, string[]>
    {
        // ends a sentence, so each brings its own mark
        ["tag"] = new[] { "sasa ke?", "kopeng.", "ya?", "pochuye ke?", "ko?" },
        ["ack"] = new[] { "ko", "mi pochuye", "ya", "ya, copy" },
        ["reqdock"] = new[] { "mi wanya dock", "milowda need a berth", "wanya berth", "looking for a berth" },
        ["reqgo"] = new[] { "mi wanya go", "milowda gonya go", "ready to leave", "time to go" },
        ["seeyou"] = new[] { "mi vedi you", "milowda vedi you", "mi pochuye", "gut to hear you" },
        ["limit"] = new[]
        {
            "{speed} m/s inside 100 m", "na more dan {speed} m/s inside 100 m", "keep under {speed} m/s inside 100 m", "{speed} m/s max inside 100 m",
        },
        ["outlimit"] = new[] { "{speed} m/s until 100 m out", "na more dan {speed} m/s until 100 m", "easy, {speed} m/s for da first 100 m" },
        ["drive"] = new[] { "Teakettle only near da docks.", "Keep da drive cold, ya?", "Na plume on my seteshang.", "Thrusters only, close in." },
        ["sorry"] = new[] { "So wa peng.", "Na ask me why.", "Bosmang say so." },
        ["lined"] = new[] { "line im gut", "you on da line", "im gut, im gut", "straight and gut" },
        ["gentle"] = new[] { "Easy, easy.", "{final} m/s or less.", "Slow and gut.", "Na scratch her." },
        ["slower"] = new[] { "slow down", "speed down", "brake, brake", "easy on da burn" },
        ["hull"] = new[] { "Beltalowda live behind dat wall!", "You break it, you pay.", "Dat is air you gonya spill!" },
        ["again"] = new[] { "back out, try wamotim", "go around", "line up wamotim", "back off and kom wamotim" },
        ["seal"] = new[] { "gut seal", "clamps on", "seal im gut", "bap sealed, kowl gut" },
        ["welcome"] = new[] { "wa koming gut", "welcome to {station}", "wa koming gut to {station}", "gut to have you xiya", "kom in, kom in" },
        ["settle"] = new[] { "Watch da step, ya?", "First drink on you.", "Bosmang say hello.", "Boots on, kopeng." },
        ["bye"] = new[] { "Oyedeng.", "Fly gut.", "Fing ematim.", "Oyedeng, kopeng.", "Go gut, and kom back." },
    };

    // ------------------------------------------------------------------ which voice

    /// <summary>Names that make a station Belter for the auto voice: Belt rocks and stations, the OPA.</summary>
    public static readonly string[] BeltNames =
    {
        "Ceres", "Eros", "Tycho", "Pallas", "Vesta", "Hygiea", "Juno", "Medina", "Anderson", "Belt", "OPA", "Rock",
        "Psyche", "Thule", "Hektor", "Trojan",
    };
    public static readonly string[] MarsNames = { "Mars", "Martian", "MCRN", "MCR", "Phobos", "Deimos" };
    public static readonly string[] EarthNames = { "Earth", "Luna", "UN", "UNN", "Lovell" };

    private static readonly char[] nameBreaks = { ' ', '-', '_', '.', ',', '\'', '(', ')', '[', ']' };

    /// <summary>A station (or ship) name that sounds Belter: auto uses the Belter voice there.</summary>
    public static bool BeltPlace(string name)
    {
        if (string.IsNullOrEmpty(name)) return false;
        foreach (var w in name.Split(nameBreaks, StringSplitOptions.RemoveEmptyEntries))
            foreach (var b in BeltNames)
                if (w.Equals(b, StringComparison.OrdinalIgnoreCase) || (b.Length > 3 && w.StartsWith(b, StringComparison.OrdinalIgnoreCase))) return true;
        return false;
    }

    /// <summary>The standard voice's extra wordings for a place: Mars', Earth's, or null.</summary>
    public static Dictionary<string, string[]> Accent(string name)
    {
        foreach (var w in (name ?? "").Split(nameBreaks, StringSplitOptions.RemoveEmptyEntries))
        {
            if (Array.Exists(MarsNames, m => m.Equals(w, StringComparison.OrdinalIgnoreCase))) return Mars;
            if (Array.Exists(EarthNames, m => m.Equals(w, StringComparison.OrdinalIgnoreCase))) return Earth;
        }
        return null;
    }

    /// <summary>The voices: auto (Belter at a Belt station, else standard), standard, belter.</summary>
    public static readonly string[] Voices = { "auto", "standard", "belter" };

    /// <summary>A voice's name tidied ("Belta" or "lang belta" = belter), or null when it's none.</summary>
    public static string NormVoice(string v)
    {
        v = (v ?? "").Trim().ToLowerInvariant().Replace(" ", "");
        if (v == "auto" || v == "") return "auto";
        if (v == "standard" || v == "std" || v == "english" || v == "inner" || v == "inyalowda") return "standard";
        if (v == "belter" || v == "belta" || v == "langbelta" || v == "creole" || v == "beltalowda") return "belter";
        return null;
    }

    /// <summary>Words fitted into lines no wider than max (by the given measure); a word longer than a line gets its own.</summary>
    public static List<string> Wrap(string text, float max, Func<string, float> width)
    {
        var lines = new List<string>();
        var cur = new StringBuilder();
        foreach (var word in (text ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
        {
            string tryLine = cur.Length == 0 ? word : cur + " " + word;
            if (cur.Length > 0 && width(tryLine) > max) { lines.Add(cur.ToString()); cur.Clear(); cur.Append(word); }
            else { cur.Clear(); cur.Append(tryLine); }
        }
        if (cur.Length > 0) lines.Add(cur.ToString());
        return lines;
    }
}

/// <summary>
/// The berth names Control hands out: official-sounding ones ("Berth C-12", "Dock 27", "Bay Delta-4"), whatever the connector
/// blocks are called. A connector keeps its name (it comes from the block's id), a station uses one style for all of
/// its berths, and no two of its berths share a name.
/// </summary>
public sealed class ControlBerths
{
    private const string Letters = "ABCDEFGH";
    private static readonly string[] Greek = { "Alpha", "Beta", "Gamma", "Delta", "Epsilon", "Sigma", "Omega" };
    private readonly Dictionary<string, Dictionary<long, string>> given = new Dictionary<string, Dictionary<long, string>>(StringComparer.OrdinalIgnoreCase);

    public string Name(string station, bool ship, long connector)
    {
        station = station ?? "";
        string place = (ship ? "ship:" : "") + station;
        if (!given.TryGetValue(place, out var berths)) given[place] = berths = new Dictionary<long, string>();
        if (berths.TryGetValue(connector, out var name)) return name;
        uint h = Mix((ulong)connector);
        uint tried = 0;
        do name = Make(station, ship, h + tried, tried++); while (berths.ContainsValue(name) && tried < 200);
        return berths[connector] = name;
    }

    public void Clear() => given.Clear();

    private static string Make(string station, bool ship, uint h, uint tried)
    {
        if (ship) return "Docking Port " + (1 + h % 6 + tried / 6 * 6); // low numbers: a ship has few
        string number = (1 + h % 24).ToString(), letter = Letters[(int)(h / 24 % (uint)Letters.Length)].ToString();
        var accent = ControlPhrases.Accent(station);
        if (accent == ControlPhrases.Mars) return "Bay " + Greek[h % (uint)Greek.Length] + "-" + (1 + h / 7 % 12);
        if (accent == ControlPhrases.Earth) return "Berth " + letter + "-" + number;
        switch (Mix(station) % 4)
        {
            case 0: return "Dock " + letter + "-" + number;
            case 1: return "Berth " + letter + "-" + number;
            case 2: return "Dock " + (1 + h % 60);
            default: return "Bay " + (1 + h % 60);
        }
    }

    /// <summary>A number well spread from an id (the same on every run, unlike GetHashCode).</summary>
    private static uint Mix(ulong v)
    {
        v ^= v >> 33; v *= 0xff51afd7ed558ccdUL; v ^= v >> 33; v *= 0xc4ceb9fe1a85ec53UL; v ^= v >> 33;
        return (uint)(v & 0x7fffffff);
    }

    private static uint Mix(string s)
    {
        ulong v = 14695981039346656037UL;
        foreach (char c in s.ToUpperInvariant()) v = (v ^ c) * 1099511628211UL;
        return Mix(v);
    }
}

/// <summary>
/// Puts Control's lines together from ControlPhrases, and remembers what it said: a template or a part isn't used again
/// until about half of the others have been.
/// </summary>
public sealed class ControlTalk
{
    public Random Rng = new Random();
    private readonly Dictionary<string, List<string>> recent = new Dictionary<string, List<string>>();
    private readonly Dictionary<string, string> said = new Dictionary<string, string>();

    /// <summary>A chance (0 to 1).</summary>
    public bool Chance(double p) => Rng.NextDouble() < p;

    /// <summary>One call as a line. vars: the names filled in; one that's empty isn't talked about.</summary>
    public string Line(string key, IDictionary<string, string> vars, bool belter, Dictionary<string, string[]> accent = null)
    {
        var table = belter ? ControlPhrases.Belter : ControlPhrases.Standard;
        if (!table.TryGetValue(key, out var list)) return key;
        string id = (belter ? "b:" : "s:") + key;
        if (accent != null && !belter && accent.TryGetValue(key, out var local) && Chance(0.5)) { list = local; id = "a:" + key; }
        said.TryGetValue(id.Substring(2), out var before);
        string line = "";
        for (int i = 0; i < 6 && (i == 0 || line == before); i++) // two wordings can come out the same
            line = Tidy(Expand(Pick(id, list, vars), vars, belter ? ControlPhrases.BelterParts : ControlPhrases.StandardParts, belter));
        said[id.Substring(2)] = line;
        return line;
    }

    /// <summary>A wording this place can use: nothing about a name that isn't there.</summary>
    public static bool Usable(string text, IDictionary<string, string> vars)
    {
        foreach (var kv in vars)
            if (string.IsNullOrEmpty(kv.Value) && text.Contains("{" + kv.Key + "}")) return false;
        return true;
    }

    private string Pick(string id, string[] list, IDictionary<string, string> vars)
    {
        var can = new List<string>();
        foreach (var t in list) if (Usable(t, vars)) can.Add(t);
        if (can.Count == 0) return "";
        if (!recent.TryGetValue(id, out var used)) recent[id] = used = new List<string>();
        while (used.Count > can.Count / 2) used.RemoveAt(0);
        var fresh = can.FindAll(t => !used.Contains(t));
        string pick = fresh[Rng.Next(fresh.Count)];
        used.Add(pick);
        return pick;
    }

    private string Expand(string text, IDictionary<string, string> vars, Dictionary<string, string[]> parts, bool belter)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < text.Length; i++)
        {
            char open = text[i];
            int end = open == '<' ? text.IndexOf('>', i) : open == '{' ? text.IndexOf('}', i) : -1;
            if (end < 0) { sb.Append(open); continue; }
            string name = text.Substring(i + 1, end - i - 1);
            i = end;
            if (open == '{') { sb.Append(vars.TryGetValue(name, out var v) ? v : ""); continue; }
            bool maybe = name.EndsWith("?");
            if (maybe) name = name.Substring(0, name.Length - 1);
            if (maybe && !Chance(0.5)) continue;
            string part = name.ToLowerInvariant();
            if (!parts.TryGetValue(part, out var list)) continue;
            string said = Expand(Pick((belter ? "bp:" : "sp:") + part, list, vars), vars, parts, belter);
            if (char.IsUpper(name[0]) && said.Length > 0) said = char.ToUpperInvariant(said[0]) + said.Substring(1);
            sb.Append(said);
        }
        return sb.ToString();
    }

    /// <summary>Spaces and marks tidied where a part was left out or brought its own mark ("kopeng.." or "ke?.").</summary>
    public static string Tidy(string s)
    {
        s = string.Join(" ", s.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries));
        return s.Replace(" ke.", " ke?").Replace("?.", "?").Replace("!.", "!").Replace("..", ".");
    }
}
