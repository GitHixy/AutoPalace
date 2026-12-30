namespace AutoPalace.UI;

/// <summary>
/// This plugin's release notes, shown after an update. Newest first - add a new entry at the top
/// whenever the assembly version in AutoPalace.csproj changes.
/// </summary>
public static partial class Changelog
{
    public static readonly Release[] Releases =
    [
        new("0.3.203", "Last stop before 1.0", [
            new(NoteKind.Fixed, "Shuffling half a yalm to and fro inside an attack no longer counts as leaving it: the bot steps in and walks out."),
            new(NoteKind.Fixed, "The walk away from an attack, or from a monster that blows up as it dies, starts at once instead of waiting seconds for a route."),
            new(NoteKind.Fixed, "After an Alteration, the bot stopped 10 yalms from the small monsters that die in one hit and turned back. It now walks right up to them."),
            new(NoteKind.Improved, "A Serenity found with the exit already open is kept for the next floor, unless three are held."),
        ]),
        new("0.3.202", "Why it does that", [
            new(NoteKind.Added, "The overlay lists the last five decisions and why: a coffer opened or left, a rest, a dodge, a defensive, a pomander used or kept. What still holds is lit, the rest goes faint. It can be turned off in Settings."),
            new(NoteKind.Added, "The overlay's height can be dragged, and NOW, DANGER and EchoAI fold away with a click on their title. The list of decisions stays in sight."),
            new(NoteKind.Improved, "After a revival nothing new is woken until the Weakness is over, unless you're late. About 4 in 10 fights begun right after getting up ended in another knock-out."),
            new(NoteKind.Fixed, "Tanks: the interrupt goes before the defensives on a room-wide blast such as Quake. Their animations could take up the whole cast."),
            new(NoteKind.Fixed, "A monster asleep in the only corridor to the exit could stop the walk for two minutes. The straight way is now taken when there is no way round."),
            new(NoteKind.Fixed, "Standing still in a doorway with the exit open, the character walked on into the wrong room. It now heads for the exit."),
            new(NoteKind.Fixed, "Ranged jobs kept trying to shoot a monster the game says is out of sight. They now walk round until it shows."),
        ]),
        new("0.3.201", "Lethargy and stuns", [
            new(NoteKind.Fixed, "Attacks slowed by Lethargy: after leaving the area, the character was taken for stuck and walked back into it before it landed. It now waits outside."),
            new(NoteKind.Fixed, "Every kind of stun, sleep and petrification is recognised. An unknown one was taken for a wall in the way, and the tries to reach cover were wasted on it."),
            new(NoteKind.Fixed, "A death to an attack without a cast is put down to the monster that landed it, not to one killed earlier on the floor."),
            new(NoteKind.Fixed, "With the map hidden, the character stopped on its way for monsters it avoids on purpose, and then went to another room, back and forth."),
        ]),
        new("0.3.200", "NPCs outside the view", [
            new(NoteKind.Fixed, "The entrance, the appraiser, the shops and the innkeeper are talked to even when the camera faces another way. The game refused, and the character stood there trying again and again."),
        ]),
        new("0.3.199", "Safer walks and Hyper-Potions", [
            new(NoteKind.Fixed, "On the way to a hiding place, the character waits for another attack that is about to land across it, instead of running through it."),
            new(NoteKind.Fixed, "With nothing left to fight and the Cairn of Passage still closed, the character walks to another room. It now stops as soon as a monster is in sight there, and pulls from a distance. It used to walk right up to the group and wake them all."),
            new(NoteKind.Added, "Hyper-Potions you bring are drunk under 30% HP in a fight too, like Super-Potions and Max-Potions. The one that heals you most goes first. Suggested by players."),
            new(NoteKind.Improved, "With the Cairn of Passage open, a lone sleeping monster that can't be passed without waking it is pulled from range first, instead of being walked into. Tanks taking packs still walk in. Reported by a player."),
            new(NoteKind.Fixed, "Holding three pomanders of Rage, one is used when three monsters are near. The small ones an Alteration makes (Pygmaioi) no longer count: they die in a hit. Reported by a player."),
            new(NoteKind.Improved, "Going back and forth against the same wall with nothing to fight in reach, the character goes to another room after 20 seconds, instead of trying the same spot again."),
        ]),
        new("0.3.198", "Manticore and walls", [
            new(NoteKind.Improved, "In manticore form (Pomander of Rage), the character goes somewhere else the second time it runs into the same wall, not the third, so less of the transformation is lost. Reported by a player."),
        ]),
        new("0.3.197", "Run time and coffers by the exit", [
            new(NoteKind.Added, "The overlay shows how long the title run has taken so far, next to the floor. Only the time inside counts, not the breaks between sessions."),
            new(NoteKind.Fixed, "A coffer next to the way out could be left behind without a way to it being looked for, when another coffer had just been given up. Reported by a player."),
            new(NoteKind.Improved, "Viper, Reaper and Samurai use their ranged attack while they wait for a monster to come, or keep away from one on purpose. They used to stand there doing nothing."),
        ]),
        new("0.3.196", "Steel for deep bosses, corners and Pox", [
            new(NoteKind.Changed, "Damage dealers on floors 131-199 keep their last Steel for the next boss, unless HP is under 25%. Without it, almost every damage dealer's fight with the bosses of 150, 160 and 170 was lost."),
            new(NoteKind.Fixed, "In a fight, a monster close enough to hit but out of sight behind a corner is walked around to. The character could stand there taking hits without fighting back."),
            new(NoteKind.Fixed, "With Accursed Pox, HP doesn't come back by resting: the character no longer stops to wait for it, and uses potions instead."),
            new(NoteKind.Fixed, "Ring-shaped attacks aimed at us on normal floors: the character goes to the safe middle at its real size, or out of the ring when that is closer."),
            new(NoteKind.Improved, "Getting out of a cone takes the shortest way out, not always the monster's back, and never through the cone."),
            new(NoteKind.Fixed, "BossMod could stop working while the next floor was loading, and the run stood still until it was reloaded."),
        ]),
        new("0.3.195", "Shared core update", [
            new(NoteKind.Improved, "Shared core updated along with the other plugins. Nothing changes in this dungeon."),
        ]),
        new("0.3.194", "Groups on the way out", [
            new(NoteKind.Fixed, "Two or more monsters asleep halfway to the open exit are now pulled out from range one by one, like those right next to it. The character could walk past them and wake both. For damage dealers and healers, and tanks where they fight one at a time. Reported by a player."),
        ]),
        new("0.3.193", "Steadier on the way out", [
            new(NoteKind.Fixed, "Going for a monster asleep on the way to the exit, it could pick it, drop it and pick it again several times a second. The one it chose now stays chosen."),
            new(NoteKind.Fixed, "Running into the same wall again with the exit already open, it now walks to the exit by itself the second time, and one possible trap on the way no longer stops it."),
            new(NoteKind.Improved, "Warriors, Dark Knights and Gunbreakers on the deep floors kill monsters under a Witching one at a time when there are three or more, so fewer are left when it wears off."),
            new(NoteKind.Fixed, "Moving a fight off the path of a monster that walks about no longer stops working after a few times on the same floor."),
            new(NoteKind.Fixed, "Hidden from one attack while another one is cast on us: it chose a way out but stood still. It now walks out of it."),
            new(NoteKind.Fixed, "Tanks no longer walk up to a monster to interrupt it on floors where abilities are blocked: they go straight to cover."),
        ]),
        new("0.3.192", "Hoards and coffers", [
            new(NoteKind.Fixed, "On its way to the Accursed Hoard it walked past sleeping monsters and only fought once attacked. They are now pulled out from range first, one at a time."),
            new(NoteKind.Fixed, "A revealed Accursed Hoard that went out of sight for a moment, during a fight or around a corner, was taken for dug up and left there. It is now gone back to."),
            new(NoteKind.Improved, "Tanks too open the gold coffers with no monster next to them before the next pack, up to 30 yalms away."),
            new(NoteKind.Fixed, "With the set running late, a gold coffer right next to us was chosen and then dropped a moment later, and not tried again. It is now opened, before the next fight."),
        ]),
        new("0.3.191", "A clear shot", [
            new(NoteKind.Fixed, "Pulls from range with a corner or something small in the way: it stood there trying to shoot, sometimes twice from the same spot. The game is now asked whether the monster is in sight before stopping, and a refused shot is tried again from closer."),
            new(NoteKind.Fixed, "Two pulled instead of one: a patrol that walked in just as the first shot went at another monster became the new target, and both came. The one already being shot at is now kept."),
            new(NoteKind.Improved, "Everyone but tanks: gold coffers with no monster next to them are opened before the next fight. Ranged jobs shot at the next monster in sight and left up to twice as many shut as tanks."),
            new(NoteKind.Fixed, "Hoard sacks: with the last one appraised, the appraiser's list could stay open and it kept clicking on it for up to two minutes. It closes it after 3 seconds."),
            new(NoteKind.Improved, "When a fight ends rooms away from where it began, it goes back for the coffers left there: from up to 80 yalms instead of 45, if the way wakes nobody."),
        ]),
        new("0.3.190", "Guarded coffers", [
            new(NoteKind.Fixed, "A gold coffer with a single monster asleep next to it, once the exit is open: when that monster could not be pulled, the same pull was tried again and again. It is now left after the first try."),
        ]),
        new("0.3.189", "More gold coffers", [
            new(NoteKind.Added, "Gold coffers with one or two monsters asleep next to them are no longer left behind once the exit is open: everyone but tanks pulls them away one by one first, with 10 minutes to spare and 70% HP."),
            new(NoteKind.Fixed, "Ranged pulls: when the game refused the shot because something small was in the way, the same spot was tried again for up to 20 seconds. Now it steps closer."),
        ]),
        new("0.3.188", "The dangerous ones first", [
            new(NoteKind.Changed, "Tanks: never four at once from floor 141. Packs of three go on as before."),
            new(NoteKind.Improved, "Who dies first: with several monsters on you, the one that hits hardest for the HP it has left. How hard each one hits comes from the fight recordings players share. Two asleep together: the harder one is pulled out first."),
            new(NoteKind.Improved, "Melee, ranged and casters: a patrol walking about in the same room as sleeping monsters is pulled first, before it joins the fight halfway."),
            new(NoteKind.Fixed, "Ranged jobs turning round before a sleeping monster no longer stop in the way of a patrol."),
            new(NoteKind.Improved, "Gold coffers in other rooms, with the exit open and time to spare, are now fetched on every floor, the deepest too, when no monster is near them nor on the way. Runs that reach the hard sets with more pomanders get through them more often."),
            new(NoteKind.Added, "Bard, Machinist and Dancer use Peloton between fights while Sprint is on cooldown."),
            new(NoteKind.Added, "Skills nobody was pressing: Troubadour (Bard), Equilibrium and Shake It Off (Warrior), Bulwark and Divine Veil (Paladin), Dark Missionary (Dark Knight), Heart of Light (Gunbreaker), Manaward (Black Mage), Addle (casters) and Second Wind (melee)."),
        ]),
        new("0.3.187", "Tisiphone's Succubus", [
            new(NoteKind.Changed, "Tisiphone (floor 150), every job but the tanks: the Fanatic Succubus is now killed instead of ignored. Most recorded deaths of those jobs came while both were hitting. It costs no time: Tisiphone eats her and heals by the HP she has left. Zombies that get close still come first, and tanks stay on the boss."),
        ]),
        new("0.3.186", "The right save slot", [
            new(NoteKind.Fixed, "Continue a run you started yourself: it suggested the slot of the bot's last run even when that run was over, and the game won't open that one. It now suggests the other slot, and a wrong pick can be corrected."),
            new(NoteKind.Fixed, "Going to an inn: the trip could stop in front of the innkeeper and give up instead of asking for the room."),
        ]),
        new("0.3.185", "Home after the run", [
            new(NoteKind.Added, "After a lost title run, or at the end of a run plan, the bot can stop and go home, to an inn you pick or to your Free Company's house. It needs Mapping the Realm. It's new and hasn't been tried in every city yet: if a trip fails, it stays where it is and says so."),
            new(NoteKind.Fixed, "The dungeon's last floor now counts as cleared when you use its exit yourself with the bot running."),
        ]),
        new("0.3.184", "Short steps in boss fights", [
            new(NoteKind.Fixed, "Turning away from a boss's gaze: since the last few versions the short step was cancelled as soon as it began, so Cold Feet (Edda Blackbosom, floor 50) could catch you. The same went for short dodges in boss fights."),
        ]),
        new("0.3.183", "Crowds, Reprisal and the last Rage", [
            new(NoteKind.Fixed, "Tanks: Reprisal no longer goes off with a monster asleep in its reach, which it woke up. Area attacks wait too while two or more sleep in reach. Reported by a player."),
            new(NoteKind.Improved, "Title runs past floor 100: with five or more monsters on you, no Witching and HP under 80%, the last Pomander of Rage is used right away instead of being saved. Reported by a player."),
            new(NoteKind.Fixed, "Rage was dropped the moment it took effect when HP was already under 25%. With three or more monsters on you it now stays for at least 5 seconds. Reported by a player."),
        ]),
        new("0.3.182", "Tanks back away with a mimic", [
            new(NoteKind.Fixed, "Tanks taking packs: after pulling a mimic from range, they now back away from the others with it."),
        ]),
        new("0.3.181", "Coffers, mimics and altered rooms", [
            new(NoteKind.Improved, "The Pygmaioi an Alteration makes are killed first: they die in a hit and count for the Cairn like any other monster. Suggested by a player."),
            new(NoteKind.Improved, "Mimics are pulled one at a time from range when others sleep next to them, by tanks too. Reported by a player."),
            new(NoteKind.Fixed, "With three of a pomander held, a coffer's one was sometimes left behind after VBM used one to make room, or for the next fight. Now that coffer comes first. Reported by a player."),
            new(NoteKind.Improved, "The wait for a dead monster's kill to count is only for when the Cairn is close to opening."),
            new(NoteKind.Improved, "Bug reports also carry the log lines from before the last death, unless the game was restarted since."),
        ]),
        new("0.3.180", "Pomanders used by VBM or by hand count", [
            new(NoteKind.Fixed, "A pomander used by hand, or by VBM's own setting to make room for a coffer's, went unnoticed, and a second one could follow for nothing "
                + "(an Intuition for a hoard already shown). Now it counts as used on that floor. Reported by a player."),
        ]),
        new("0.3.179", "Dodging right after a pomander", [
            new(NoteKind.Fixed, "A dodge that started right after a pomander took the short pause it causes for a wall, and gave up the right way out. Reported by a player."),
        ]),
        new("0.3.178", "Clemency, and coffers when late", [
            new(NoteKind.Added, "Paladin: Clemency in a fight, under 50% HP when no instant potion is about to be ready and under 35% in any case. Before, it was "
                + "only cast between fights. Reported by a player."),
            new(NoteKind.Fixed, "Title runs from floor 101, behind schedule: gold coffers were ignored for the rest of the floor, even right next to the way. Now those "
                + "within a few steps are always opened, and those a little farther with 5 minutes or more to spare. Reported by a player."),
            new(NoteKind.Fixed, "Title runs from floor 101: with one coffer guarded by sleeping monsters, the free ones nearby were left too. Now the free gold ones "
                + "are opened, with 5 minutes or more to spare."),
        ]),
        new("0.3.177", "Gold coffers by the way out", [
            new(NoteKind.Fixed, "Title runs from floor 101: with the Cairn open, gold coffers more than about 5 yalms off the way were left behind, "
                + "even with plenty of time in the set. Now they're opened with 5 minutes or more to spare, when nothing is asleep near them. Reported by a player."),
        ]),
        new("0.3.176", "Waiting for the kill to count", [
            new(NoteKind.Fixed, "Monsters that blow up as they die count as killed about 2 seconds later. With the Cairn still closed, the bot could start "
                + "another fight in between for nothing. Now it waits for that kill to count. Suggested by a player."),
            new(NoteKind.Fixed, "The Raising switch in the pomander settings: turned off, one was still used early on a title run. Now it stays in the bag until HP "
                + "gets low in a fight. Reported by a player."),
            new(NoteKind.Improved, "The pomander settings say what they do, and warn that VBM's own automatic pomanders should be off while the plugin's are on."),
        ]),
        new("0.3.175", "Shields, and finishing the boss", [
            new(NoteKind.Fixed, "Boss almost dead with adds around (Tisiphone, floor 150): the target kept jumping between the boss and the adds, "
                + "and tanks took about twice as long as they should to finish. Now it stays on the boss. Reported by a player."),
            new(NoteKind.Added, "Reaper, Summoner, Samurai and Pictomancer now use their own shield in every fight: Arcane Crest, Radiant Aegis, "
                + "Third Eye (Tengentsu) and Tempera Coat. Before, plain attacks never set them off. Asked by a player."),
        ]),
        new("0.3.174", "EchoAI watches the patrols", [
            new(NoteKind.Added, "EchoAI follows the monsters that walk about and learns their rounds on the floor. When one is about to come within reach of a fight with one or two monsters, the fight moves off its path before it joins. The overlay says which one is coming and in how many seconds. A tank taking packs still takes them."),
            new(NoteKind.Fixed, "Moving a fight away from sleeping monsters: once at the quiet spot, VBM could walk you straight back next to them. Now you stay there until the monster has come to you. And the spot is no longer picked next to another monster that sleeps."),
            new(NoteKind.Improved, "When turning off BossModReborn takes some of VBM's functions away, the plugin now says so and how to fix it, instead of only that VBM isn't answering. Reported by a player."),
            new(NoteKind.Improved, "An answer to one of your bug reports is now hard to miss: a pulsing bar across the overlay and the main window, until you click it to read."),
            new(NoteKind.Fixed, "With Mapping the Realm, on the first floor with a new layout VBM could be without a map of the walls for half a minute, and get stuck on the rocks in the middle of rooms. Now it waits for the floor to be in place, and tries again sooner. Reported by a player."),
        ]),
        new("0.3.173", "Let them sleep", [
            new(NoteKind.Added, "Cinematic camera: twelve new shots. Zooms out and in, from the floor up, straight down; in a fight what the monster sees, over its shoulder, a duel from the side; on a boss its entrance, the whole room from above and one for the victory."),
            new(NoteKind.Fixed, "Past floor 100 a Rage often went a few seconds after a Witching, on monsters that had just become harmless. Now it goes only for those that can still hit you, and the others are kept for later. Reported by a player."),
            new(NoteKind.Fixed, "Tanks: with one or two monsters on you, area attacks could wake others sleeping right next to the fight, most of all a Warrior's under Raw Intuition or Bloodwhetting. Now they hit one at a time there, unless the plan has room for the ones asleep. Reported by a player."),
        ]),
        new("0.3.172", "The camera follows the run", [
            new(NoteKind.Fixed, "The cinematic camera's key works only while this plugin is running, and the camera goes off when the run ends. With the same key set in several of the plugins, one that wasn't playing could answer."),
        ]),
        new("0.3.171", "Straight out of attacks", [
            new(NoteKind.Fixed, "With Mapping the Realm, a short step out of an attack could turn into a jump: it backed up into the attack for the run-up first. Now, with nothing in the way, it walks straight out."),
        ]),
        new("0.3.170", "The gold next to the silver", [
            new(NoteKind.Fixed, "With the aetherpool at 99/99 silver coffers are left, but while one was the closest, the gold ones nearby were skipped too, even one it was already walking to. Now the free gold ones are opened. Reported by a player."),
        ]),
        new("0.3.169", "Walls on floors 81 to 110", [
            new(NoteKind.Fixed, "With Mapping the Realm and no vnavmesh, VBM had no map of the walls on floors 81 to 110: the doors there are deeper, and the rooms never came together into one map. It ran straight at walls and got stuck. Now the map is drawn there too. Reported by a player."),
        ]),
        new("0.3.168", "Cinematic camera", [
            new(NoteKind.Added, "Cinematic camera: pick a key in Settings, BossMod and feedback, and press it to film the bot. The camera cuts between seven kinds of shot. The interface goes away: what's left is the fight's numbers, your HP and the target's, and a panel with what the bot is doing. The key again brings everything back. It changes only the picture, not how the bot plays."),
            new(NoteKind.Fixed, "With Mapping the Realm doing the walking, it could run into the wall beside a door and stay there. The map of the walls we draw for VBM showed the sides of a doorway as open ground: now only its middle is, and VBM goes through there. Reported by a player."),
            new(NoteKind.Fixed, "Maps already drawn that way are drawn again on their own, once, the first time you're on those floors. VBM uses the new one from the next time you enter."),
        ]),
        new("0.3.167", "A room of mimics", [
            new(NoteKind.Changed, "The pomander of Alteration was never used, so with three held the next one stayed in its coffer. On title runs one of three is now used when the next floor is among floors 21 to 98: it turns one room there into mimics or mandragoras. Never before a boss, never with a Flight, and not when the set runs late."),
            new(NoteKind.Improved, "On a floor changed that way a Fortune goes first, so the mimics can leave coffers."),
            new(NoteKind.Improved, "Tanks pull nothing more in while they fight a mimic."),
            new(NoteKind.Improved, "The mandragoras an Alteration makes never attack first, so it no longer goes round them or counts them as guards."),
        ]),
        new("0.3.166", "The next room's gold", [
            new(NoteKind.Improved, "About a quarter of the gold coffers were in rooms it never walked into. With the exit open and at least 10 minutes to spare, it now fetches the free ones close by, for more pomanders. Only when no monster is asleep around them or on the way, and no possible trap either. Up to floor 100. Suggested by a player."),
            new(NoteKind.Improved, "With three pomanders of Witching the next one stays in its coffer, and on many floors it held three without using any. Holding three, it now uses one on two monsters instead of waiting for three. Not while a tank takes packs. On title runs, floors 21-180, one of three Rages now goes on the kills in the same way. Suggested by a player."),
            new(NoteKind.Changed, "Mapping the Realm (2.0 or later) now does the walking in place of vnavmesh. Install it, then turn vnavmesh off: the setup guide has its repository and reminds you when both are on. If you only have vnavmesh, everything works as before."),
            new(NoteKind.Added, "VBM draws the walls and pillars of a floor with vnavmesh, and without it would walk into them. With Mapping the Realm, the plugin now draws that map for it."),
            new(NoteKind.Added, "A badge in the overlay tells what walks and whether the ground here is ready (its mesh), still being built or missing."),
            new(NoteKind.Fixed, "On the way to the open exit, a walk cut short by a fight counted as being stuck. After three of them it could stand still for up to a minute."),
        ]),
        new("0.3.165", "Quiet feet", [
            new(NoteKind.Improved, "Monsters that hear: it walked past them until a fight began, then ran and woke them too. Now it keeps walking near them in a fight as well, and runs as soon as a monster casts, there's something to get away from, or HP is under 50%. Not for tanks taking packs. Reported by a player."),
            new(NoteKind.Improved, "The last pomander of Strength was kept for the boss even with the set about to run out. With seven minutes left and the boss not reached, it is used at once: it lasts to the end of the set. Suggested by a player."),
        ]),
        new("0.3.164", "Gold after getting stuck", [
            new(NoteKind.Fixed, "Getting stuck near a coffer switched off all the coffers of that floor, gold ones in other rooms included. Now only those within 20 yalms of that spot are left, and the others we come by are opened. Reported by a player."),
        ]),
        new("0.3.163", "The other way round", [
            new(NoteKind.Fixed, "Damage dealers and healers: when pulling one monster out of a group from range failed, it walked into the group instead. Now it stays out, and Machinist, Bard and Dancer send the first shot themselves when VBM doesn't."),
            new(NoteKind.Improved, "Big groups, such as treasure rooms: when one monster can't be pulled out on its own, it tries from a tighter spot and then another monster of the group, before anyone walks in among them. Reported by a player."),
            new(NoteKind.Fixed, "In a room with a block in the middle and possible traps all along one side, it stood there and then walked over them. Now it looks for the way round the other side first, up to 40 yalms longer, as long as that wakes no more monsters. Reported by a player."),
            new(NoteKind.Improved, "Resting, or waiting out a trap's debuff, with a monster close by: it goes to a quiet spot first, and moves again when one comes along. Reported by a player."),
        ]),
        new("0.3.162", "Time for gold", [
            new(NoteKind.Improved, "Gold coffers with the way out open: a longer walk for them, up to 50 yalms instead of 25, before the deep floors and with 10 minutes or more to spare in the set. Still not with monsters asleep around them or on the way. Suggested by a player."),
        ]),
        new("0.3.161", "Not when you're nearly out", [
            new(NoteKind.Fixed, "Tanks: an attack to run or hide from (the Orthos Kelpie's Bloody Puddle, the Heavenly Naga's Baleful Roar) used the invulnerability two seconds before it landed, even when you were about to get out of it. Now it's kept if you get there in time. Reported by a player."),
        ]),
        new("0.3.160", "Eyes on the target", [
            new(NoteKind.Fixed, "Every job but the tanks: skills that hit several monsters could go off at two sleeping ones up to 25 yalms away instead of at the target, and wake both. Machinist above all, with Checkmate and Double Check. Off the boss floors they now always go at the target."),
            new(NoteKind.Fixed, "Every job but the tanks: in a fight with one monster, a dodge could bring a sleeping one closer, and the next shot went to it. Now the target stays the same until it's dead."),
            new(NoteKind.Fixed, "With three of a pomander already, one is used to take the coffer's. About one time in ten the coffer was then left, because the way out had opened or a monster attacked. Now we go back for it, and none is used for a coffer we can't get back to. Reported by a player."),
        ]),
        new("0.3.159", "Your run, continued", [
            new(NoteKind.Added, "Continue a solo run you started yourself: in the main window, pick its floor and save slot and it becomes the title run. Suggested by a player."),
            new(NoteKind.Fixed, "Started inside a run of yours, the plugin began a new attempt after the set and could reset a save slot. Now it stops there and leaves both saves alone."),
            new(NoteKind.Fixed, "A Pomander of Steel was used for low HP with the last monster already dying. Now it's kept when the fight is about to end, unless HP is under 25%. Reported by a player."),
        ]),
        new("0.3.158", "Let them sleep", [
            new(NoteKind.Fixed, "Machinist: a skill that splashes could still wake a monster next to the target: the hold came late and ended as the target walked away. Now it covers everything on you and lasts 2 seconds longer."),
        ]),
        new("0.3.157", "No coffer left behind", [
            new(NoteKind.Fixed, "Every job but the tanks: with one coffer left alone because monsters sleep around it, the free ones nearby were left too. Now they're opened."),
            new(NoteKind.Fixed, "Machinist: Checkmate, Double Check and Ricochet splash around the target and woke who slept next to it. They wait until nobody does."),
        ]),
        new("0.3.156", "A card, not a window", [
            new(NoteKind.Improved, "What's new after an update is now a small card in the bottom right corner that leaves by itself, never in a fight. Settings, After an update: the card, the full window, or nothing. Suggested by a player."),
            new(NoteKind.Fixed, "With a required plugin missing, the main window opened at every login. Now the card says which one, and the window opens only if you ask."),
            new(NoteKind.Improved, "An attack that throws you or draws you in, with a known or possible trap on the way: Arm's Length or Surecast goes up just before it lands, if ready."),
        ]),
        new("0.3.155", "Out first, then the pomander", [
            new(NoteKind.Fixed, "Using a pomander roots you for about a second and a half, and it could happen in the middle of a dodge, with the attack about to land. Now it waits until you're out."),
            new(NoteKind.Fixed, "Rage taken as a last resort was dropped a second later under 40% HP, for nothing. In a fight it now stays until 25%, and hard hits are still dodged while transformed."),
            new(NoteKind.Improved, "A death is put down to the attack that really landed, so the right one is learned from."),
        ]),
        new("0.3.154", "Let them sleep", [
            new(NoteKind.Fixed, "Dodging and backing away from a pack wake fewer monsters: it turns back sooner when it nears sleeping ones, and takes the quieter way out of an attack when there's time."),
            new(NoteKind.Fixed, "On a floor with knockbacks disabled, Rage kills nothing and keeps you from healing. If you're in that form there, whoever used it, it goes back to normal at once. BossMod's Auto-poms option can use one by itself: best turned off, full stacks are already taken care of. Reported by a player."),
            new(NoteKind.Improved, "EchoAI's part of the overlay is calmer: a smooth line that turns red only from 30% risk, and a window that no longer changes height during fights."),
            new(NoteKind.Improved, "When EchoAI sees danger, a tank's short defensive and a spare instant potion can go in a little sooner. It's a small help, and it's still learning."),
        ]),
        new("0.3.153", "Around the traps, in a fight too", [
            new(NoteKind.Fixed, "In a fight, a monster behind possible traps: the way around them was found but never walked, and it kept throwing ranged attacks from where it stood. Now it walks there. Reported by a player."),
            new(NoteKind.Improved, "Fight recordings say where an attack is aimed and when a monster is stunned, asleep, bound or slowed, and no longer count damage given back to a monster as damage to you."),
        ]),
        new("0.3.152", "The short way out", [
            new(NoteKind.Fixed, "A dodge could leave a safe spot and run through the attack to get behind the monster. With no time for that it now takes the nearest way out."),
            new(NoteKind.Improved, "Two Pomanders of Flight are saved up for the deep floors, where they save the most time. They still go sooner when the set is late. Suggested by a player."),
        ]),
        new("0.3.151", "Idle hands", [
            new(NoteKind.Fixed, "Warrior, on bosses: out of reach under Inner Release it stood there doing nothing. It now throws its axe until it's back in. Reported by a player."),
            new(NoteKind.Fixed, "A walk to the next room could end right on a known trap: it now ends clear of them. Reported by a player."),
            new(NoteKind.Improved, "Two attacks at once: the narrow safe place between them is found sooner."),
        ]),
        new("0.3.150", "Out of the way, on the move", [
            new(NoteKind.Fixed, "Two attacks at once: it stays clear of the first until it lands, then of the second."),
            new(NoteKind.Fixed, "Thrown by a knockback while leaving an area: it picks a new way out from where it lands."),
            new(NoteKind.Improved, "Tanks, on the deep floors: still inside a deadly area as it lands, the invulnerability goes up in the last second."),
            new(NoteKind.Fixed, "Standing still in the doorway between two rooms, and out of combat with nothing in the way: it moves on sooner."),
            new(NoteKind.Improved, "Effects that punish any movement or action (Pyretic): it stands completely still until they end."),
            new(NoteKind.Added, "Fight recordings also hold what the plugin chose to do and what it had at that moment, for EchoAI to learn from. EchoAI still only watches. Settings turn the recordings off."),
        ]),
        new("0.3.149", "Lessons from your reports", [
            new(NoteKind.Fixed, "A gaze and a ground attack together: it no longer looks away so long that the other one lands."),
            new(NoteKind.Fixed, "An open exit behind possible traps: from 90% HP it walks out instead of waiting for minutes."),
            new(NoteKind.Improved, "Tanks under Amnesia leave coffers with three or more monsters asleep around them."),
            new(NoteKind.Improved, "Nybeth Obdilord (100): the only Resolution you hold is kept for the last wave of Corses, and Lust goes on the first."),
        ]),
        new("0.3.148", "Out of the dead ends", [
            new(NoteKind.Fixed, "Walking back and forth in one spot with possible traps on every way out: it gets out at once instead of starting over (thanks to a player's report)."),
            new(NoteKind.Fixed, "Answers to bug reports also reach those who sent them from an older version."),
        ]),
        new("0.3.147", "The dev has responded", [
            new(NoteKind.Added, "Answers to your bug reports: when there is one, \"The dev has responded\" shows in the overlay and the main window. Click it to read the answer and where your report stands."),
        ]),
        new("0.3.146", "Ready for the meteors", [
            new(NoteKind.Fixed, "Gudanna and Dendainsonne (80, 180): tanks keep their invulnerability for Ecliptic Meteor, and use it only when the hit would be the last."),
            new(NoteKind.Improved, "Dendainsonne: a Warrior saves Inner Release and its gauge for the meteors, and Lust waits until they are close."),
            new(NoteKind.Improved, "Anzu (176-179): tanks fight it alone."),
            new(NoteKind.Added, "Super-Potions and Max-Potions you bring are drunk under 30% HP in a fight."),
        ]),
        new("0.3.145", "Traps and blame", [
            new(NoteKind.Fixed, "The HP you lose when a trap's transformation wears off is no longer blamed on a monster."),
        ]),
        new("0.3.144", "Safer bosses", [
            new(NoteKind.Fixed, "Bosses: tanks and melee no longer hold on to the boss for too long before moving to safety."),
            new(NoteKind.Improved, "Yaquaru and Yulunggu (floors 70 and 170): the whole boss is led out of the puddle that hastes it."),
            new(NoteKind.Improved, "Getting behind a monster no longer leads into another one's attack."),
            new(NoteKind.Fixed, "Circles that fall on the ground are left by their own middle, not the caster's."),
        ]),
        new("0.3.143", "Better dodges, safer tanks", [
            new(NoteKind.Fixed, "Attacks that come in two parts: the bot no longer walks back in before the second one lands."),
            new(NoteKind.Improved, "When two attacks overlap, it picks the way out that is clear of both, or stuns one of them."),
            new(NoteKind.Improved, "Bosses up to floor 50: tanks and melee keep hitting until it's really time to move."),
            new(NoteKind.Improved, "Interrupts and stuns are saved for the attacks that need them, and only used in reach."),
            new(NoteKind.Fixed, "No more waiting in an empty room when possible traps surround the way on."),
            new(NoteKind.Fixed, "A trip out for potions always comes back with some."),
        ]),
        new("0.3.142", "Better footwork, fewer lost coffers", [
            new(NoteKind.Fixed, "The end of a run: the last floor counts as cleared as soon as its exit is used, and the duty is never left while the next floor is still loading."),
            new(NoteKind.Fixed, "Goal set to floor 100: the game gives Lonely Explorer for a score past 100, so the run now goes on after that boss until it ends, instead of stopping there."),
            new(NoteKind.Fixed, "A cone and a wide blast cast at the same time: the bot walks once to a spot safe from both, instead of turning back and forth between the two."),
            new(NoteKind.Fixed, "Coffers: some were given up without even a look, after another one couldn't be reached. Each coffer now gets its own try."),
            new(NoteKind.Improved, "A coffer waiting for a pomander to be used is opened before stopping to eat, and an empty room is left at once."),
            new(NoteKind.Improved, "Attacks that hit one half of the room and then the other: the bot takes the free side and crosses over for the second half."),
            new(NoteKind.Fixed, "Where the walking map has a gap, the bot walks straight on past it instead of standing there."),
        ]),
        new("0.3.141", "Tell us what went wrong", [
            new(NoteKind.Added, "\"Report a bug\", in the overlay and in Diagnostics: tell us what went wrong without leaving the game. The plugin's log goes with it unless you leave it out, without your character's name. Every report is read."),
            new(NoteKind.Fixed, "A coffer with a pomander you have three of: the bot uses one and opens it again to be back at three. It sometimes tried again too early and lost one."),
            new(NoteKind.Fixed, "Between fights the bot stood still under an attack cast on it from afar. Now it steps out at once, on every job."),
            new(NoteKind.Improved, "Floors without natural regen: the regen potion is used under 60% HP between fights, and jobs other than tanks pull pairs apart."),
            new(NoteKind.Fixed, "Changing the save slot while at the entrance counts at once. If the game refuses a slot four times in a row, the bot stops and says so."),
            new(NoteKind.Improved, "Tomestones: if Knightshopper hasn't been told to buy for this plugin, the settings and the start of a run say so and show where to allow it."),
        ]),
        new("0.3.140", "Coffers, the hoard and potions", [
            new(NoteKind.Improved, "EchoAI sees more of the fight and warns of more dangers. In the overlay its danger is a live line of the last minute, with what it's looking at. It still only watches."),
            new(NoteKind.Fixed, "The hoard counter goes up when the Accursed Hoard's coffer is opened, not when the hoard is found. The bot opens that coffer itself, before anything else on the floor."),
            new(NoteKind.Fixed, "A coffer with a possible trap on the way was given up for the whole floor. Now it's tried again from other places. One left because monsters slept around it is taken once they're gone."),
            new(NoteKind.Fixed, "A coffer with a pomander you're full on is left alone on floors where items are blocked. The bot kept trying to use one."),
            new(NoteKind.Improved, "Floors 173-176: wolves whose bite leaves Frostbite die first when they come in a group."),
            new(NoteKind.Changed, "Potions are bought between sets whenever fewer than 20 are left, in stacks of 20."),
            new(NoteKind.Improved, "A regen potion no longer goes over one that's still running. While resting, only one potion is used at a time."),
            new(NoteKind.Improved, "Warrior: under Raw Intuition it uses AoE from two monsters up, to heal more."),
            new(NoteKind.Added, "Overlay: food and stat potions are among the buffs, with the time they have left."),
        ]),
        new("0.3.139", "EchoAI starts watching", [
            new(NoteKind.Added, "EchoAI, the plugin's own model: in every fight the overlay shows how likely your HP is to fall under 30% in the next ten seconds, why, and how its warnings turned out. It runs on your PC and for now only watches. The fight recordings you share train it, and the plan is to let it make decisions; Settings turn sharing off."),
            new(NoteKind.Improved, "Amnesia: Serenity is used in a fight too. With the exit open the last one is kept for a later floor."),
            new(NoteKind.Improved, "Resting after a fight: more kinds of bleeding and burning are recognised, and a regen potion is drunk at once."),
            new(NoteKind.Improved, "Coffers left for the traps around them are tried again after a Safety or a Sight."),
            new(NoteKind.Improved, "Floors 101-179: gold coffers off the way are fetched while no Steel is held for the boss."),
            new(NoteKind.Changed, "Floor reports also say which pomanders you held when the floor began."),
        ]),
        new("0.3.138", "A trap map made by players", [
            new(NoteKind.Fixed, "The invulnerability goes up before a Slime or a Bomb blows up next to you."),
            new(NoteKind.Improved, "Coffers: once the monsters are gone, the coffers left in a cleared room are opened when the set has time for them, not only when the floor does."),
            new(NoteKind.Added, "A trap map made by all players: every trap shown by Sight or stepped on is shared, and downloaded again every few hours."),
            new(NoteKind.Fixed, "The last floor is walked to its exit. Before, the bot left as soon as the last boss was down, which could have cost the title."),
            new(NoteKind.Fixed, "Stuns that were chosen but never went out."),
            new(NoteKind.Fixed, "Turned into an owlet or a toad by a trap with two or more monsters on you, the bot runs until it wears off instead of standing there. It also no longer wastes its tries at pomanders meanwhile."),
            new(NoteKind.Fixed, "Getting close to a monster to dodge a donut attack (the Dragon's Voice) goes round the known traps, like the other dodges."),
            new(NoteKind.Fixed, "Tanks interrupt a blast that fills the room before running from it, and step up to 6 yalms to reach the monster."),
            new(NoteKind.Fixed, "Interrupts and stuns the game dropped without a word are asked for again."),
            new(NoteKind.Fixed, "Walking a monster away from its sleeping neighbours no longer crosses a known trap on the first few steps."),
            new(NoteKind.Fixed, "The invulnerability isn't spent on a cast that was blamed for a death but has never done any damage. Casts are only remembered as deadly when they really were."),
            new(NoteKind.Improved, "Still losing health to poison, bleeding or burns after a fight: a regen potion at once, instead of resting against it."),
            new(NoteKind.Improved, "Silver coffers beside the exit wait for 85% health, as some of them blow up."),
            new(NoteKind.Improved, "The second Serenity is kept for the next floors when the exit is already open."),
            new(NoteKind.Improved, "A tank on floors nobody knows yet takes no more monsters at once than on the floors before."),
        ]),
        new("0.3.137", "Deep tank packs stay careful", [
            new(NoteKind.Changed, "Tanks on the deep floors (Palace from 101, Orthos from 31): where all players' packs lose more than 4% of the floors, "
                + "a pack is only taken with the big defensives ready, or one of them and potions to spare."),
        ]),
        new("0.3.136", "Tanks back to packs", [
            new(NoteKind.Fixed, "Tanks: two deaths on a set of ten floors, however long ago, switched packs off there for good. "
                + "It now goes by the share of floors lost: over one in ten means one monster at a time."),
        ]),
        new("0.3.135", "No more waiting behind possible traps", [
            new(NoteKind.Fixed, "Standing still for minutes with nothing left to fight, because every way on passed a few possible traps. "
                + "At 90% HP or more it now takes the way past the fewest of them."),
            new(NoteKind.Fixed, "Tanks: with two deadly casts at once, the stun no longer goes on the monster the interrupt has just stopped."),
            new(NoteKind.Improved, "Tanks: the invulnerability counts hits that take a fixed share of max HP in full, since Rampart doesn't make them smaller."),
            new(NoteKind.Improved, "Gudanna (80) and Dendainsonne (180), all jobs but tanks: out from between the tornado and the wall before it starts to hit."),
        ]),
        new("0.3.134", "Who keeps switching VBM off?", [
            new(NoteKind.Fixed, "Another plugin that keeps switching VBM off made the character walk 3 yalms and stand still until the next check, 4 seconds later. "
                + "VBM now comes back on at once, and the chat names the loaded plugins that could be behind it."),
        ]),
        new("0.3.133", "No more waiting out the hour", [
            new(NoteKind.Fixed, "Two minutes around the same spot with every way refused: straight on to the Cairn's room or the nearest monster, possible traps or not. "
                + "One run stood in a room on floor 18 for 35 minutes, until the set's hour was up."),
        ]),
        new("0.3.132", "A trap map of our own", [
            new(NoteKind.Added, "When Palantir has no full trap map, the plugin adds the spots where players set off a trap in the shared recordings, 472 so far, "
                + "and passes them on to VBM. Connecting Palantir to its shared map is still much better: the chat tells you when it isn't."),
        ]),
        new("0.3.131", "No stun for nothing", [
            new(NoteKind.Improved, "A monster that shrugs off a first stun gets no more, whatever the monster list says (the Deep Palace Effigy did, 15 times out of 15). The stun is kept for others."),
            new(NoteKind.Fixed, "The warning about a missing trap map also comes when Palantir knows only a few dozen spots: the shared map has about 200 or more."),
        ]),
        new("0.3.130", "What gets in the way", [
            new(NoteKind.Changed, "Wrath Combo with its Auto-Rotation on now stops Start: it presses buttons on top of VBM's. Its combos alone are fine."),
            new(NoteKind.Changed, "The floor reports also say which plugins from a fixed list of ones that could get in the way are loaded, and no others, to find out "
                + "which should be off during a run."),
        ]),
        new("0.3.129", "Do you see the traps?", [
            new(NoteKind.Added, "A message in the chat when Palantir has no trap map to give: without it, known traps can't be avoided. It says what to check. "
                + "Nearly every harmful trap in the shared recordings was on a spot Palantir's map has."),
            new(NoteKind.Changed, "The floor reports also say how many trap spots Palantir knows, to find out why some installations step on far more traps than others."),
        ]),
        new("0.3.128", "Ah Puch's Followers", [
            new(NoteKind.Improved, "Ah Puch (floor 140), tanks: the strong hits are saved for his Followers, which come on a fixed clock, so that both die before "
                + "the Scream. In the recorded deaths the second was still alive, and its Tornado hits for 99,999."),
            new(NoteKind.Fixed, "Ah Puch and Ixtab (floor 40), tanks: the invulnerability went up too early and could run out just before the Shadow Flare. It now covers "
                + "both the Tornado and the Shadow Flare, whatever defensives are up."),
            new(NoteKind.Fixed, "Running to one of Ah Puch's Followers went straight through the burning puddles on the ground, up to 70% of max HP. The way now goes round them."),
        ]),
        new("0.3.127", "Stand still and shoot", [
            new(NoteKind.Fixed, "Pulling a monster out of a group from range, casters, healers and ranged jobs kept walking into the group. They now really stand "
                + "still until the shot has landed."),
            new(NoteKind.Improved, "They only shoot once the monster is in sight, instead of waiting behind a wall."),
            new(NoteKind.Fixed, "A Red Mage halfway through its combo did nothing while its target was out of reach."),
        ]),
        new("0.3.126", "Out of the fire", [
            new(NoteKind.Added, "Safety net for damage dealers and healers: standing still in an attack marked on the ground that is about to land, you're now "
                + "walked out of it, no farther than needed."),
            new(NoteKind.Fixed, "Red Mage no longer uses Corps-a-corps: the dash went straight over known traps and into the reach of dangerous monsters."),
            new(NoteKind.Fixed, "Turning away from sleeping monsters stopped working while the monsters on you were transformed by a Pomander of Witching."),
        ]),
        new("0.3.125", "Always fight back", [
            new(NoteKind.Fixed, "After looking for monsters in vain, VBM could stay paused: you then stood in a fight without attacking until the floor ended. "
                + "It's now always switched back on, and never left paused in a fight."),
        ]),
        new("0.3.124", "Out of the way", [
            new(NoteKind.Fixed, "While being moved away from sleeping monsters, you could stand still in an attack marked on the ground. Now VBM gets the "
                + "movement back at once to step out of it."),
            new(NoteKind.Fixed, "Silver coffers are left alone while a monster is being pulled, and opened after the fight: one blowing up takes 70% of your HP."),
        ]),
        new("0.3.123", "Moving when it matters", [
            new(NoteKind.Fixed, "Jobs that cast spells no longer stop to cast while running from an attack: moving comes first and breaks off the spell. "
                + "They could stand still several times on the way to cover."),
            new(NoteKind.Improved, "Red Mage heals itself with Vercure between fights."),
            new(NoteKind.Fixed, "With the Cairn open and VBM standing still, you walk there after 4 seconds instead of up to 30."),
            new(NoteKind.Fixed, "A boss is no longer fought while still transformed by a Pomander of Rage from the floor before."),
            new(NoteKind.Improved, "Once everything on you is transformed by a Pomander of Witching, no Steel or Rage is spent on it as well."),
            new(NoteKind.Improved, "Monsters asleep on the way to the Cairn are still pulled one at a time when the run is only a little behind schedule."),
            new(NoteKind.Fixed, "A floor could go missing from the run history when its file was being read at that moment."),
        ]),
        new("0.3.122", "Never two at once", [
            new(NoteKind.Improved, "Past floor 100, jobs other than tanks pull pairs apart too, not just groups of three. In recorded floors, all the deaths there "
                + "came with two monsters at once."),
            new(NoteKind.Fixed, "A monster that couldn't be pulled on its own is tried again after each kill, instead of being given up for the whole floor."),
            new(NoteKind.Fixed, "A monster that walks off while you're pulling it is followed."),
        ]),
        new("0.3.121", "Clear the way out", [
            new(NoteKind.Fixed, "With the Cairn open, a group asleep on your way to it, or to a coffer next to it, is pulled apart one monster at a time. "
                + "Tanks taking packs still walk through."),
            new(NoteKind.Fixed, "With the Cairn open but out of sight, you no longer stand still: you walk to where the map says it is."),
            new(NoteKind.Fixed, "No more going back and forth in a doorway between a coffer to leave alone and the way out."),
            new(NoteKind.Fixed, "A possible trap right on the way to a group no longer means walking into all of it: pulling one out is tried again a little further on."),
        ]),
        new("0.3.120", "No items, no company", [
            new(NoteKind.Fixed, "On floors that block potions and pomanders, two monsters asleep close together are pulled apart too. It used to take three or more, "
                + "and pairs woke up together."),
            new(NoteKind.Improved, "On those floors, jobs other than tanks and healers rest up to 95% HP before each fight."),
            new(NoteKind.Fixed, "No potion is drunk on the way to cover from a big attack: only when there's no cover in reach."),
            new(NoteKind.Fixed, "A ranged pull refused because of a wall: you walk on until you see the monster instead of trying again from the same spot."),
        ]),
        new("0.3.119", "One at a time", [
            new(NoteKind.Fixed, "With two or more monsters asleep right by the open Cairn, jobs other than tanks pull them one at a time before stepping on. "
                + "It used to wake them all at once."),
            new(NoteKind.Fixed, "Too close to a group to pull one monster out of it, you step back to where it can be done instead of walking into all of them."),
            new(NoteKind.Fixed, "A boss about to die is finished off before its adds. Ah Puch was at 3% in a run that ended chasing his."),
            new(NoteKind.Improved, "Fight recordings also hold the hits you take and the skills and items you use. Still no names and no other players, "
                + "and \"Share fight recordings\" in Settings turns them off."),
        ]),
        new("0.3.118", "Softer hits", [
            new(NoteKind.Added, "Melee and physical ranged jobs use Arm's Length, Feint (melee) and Dismantle (Machinist) against auto-attacks, which are "
                + "most of the damage they take. Under Arm's Length monsters hit every 3.6 seconds instead of 3."),
            new(NoteKind.Improved, "Melee jobs rest between fights up to 80% HP instead of 95%, except on deep floors."),
            new(NoteKind.Improved, "Bloodbath goes up when there's HP to win back and enough of the fight left, no longer on a monster about to die."),
        ]),
        new("0.3.117", "Round the wall", [
            new(NoteKind.Fixed, "Running out of a big attack, a wall in the way no longer leaves you standing in it: you go round, "
                + "when there's time to get out before it lands."),
        ]),
        new("0.3.116", "Lessons from every fight", [
            new(NoteKind.Added, "Fight recordings, on by default: with each floor's report goes a small recording of its fights (about 6 KB): where you and the "
                + "monsters stood, casts, HP and the effects on you. No names, no other players. Dodges, pulls and boss fights get better from them. "
                + "\"Share fight recordings\" in Settings turns them off, and with \"Share anonymous stats\" off nothing is sent."),
            new(NoteKind.Fixed, "Coffers right next to you or next to the way out are opened on slow floors too. After 3 minutes on a floor they were all "
                + "left behind, which cost DPS the most."),
            new(NoteKind.Fixed, "On the way to the Cairn, you stop for a coffer in reach instead of walking past it."),
            new(NoteKind.Fixed, "Traps shown by a Sight are walked around with room to spare."),
            new(NoteKind.Fixed, "The target no longer flickers on the way to an Accursed Hoard or the Cairn: VBM kept taking one the plugin had just let go."),
            new(NoteKind.Fixed, "In cover from a big attack, VBM no longer walks you back out before it goes off."),
            new(NoteKind.Fixed, "An Accursed Hoard with no trap-free way to it is looked at again from further on, instead of being given up for the whole floor."),
            new(NoteKind.Added, "A \"More plugins\" page: the other deep dungeon plugins, the engine they share, and what donations go towards."),
        ]),
        new("0.3.115", "Ready in a moment", [
            new(NoteKind.Added, "Overlay: a thin bar under a potion's name fills up while it recharges, and goes away once it's ready."),
            new(NoteKind.Added, "The plugin site counts the runs going on right now. The plugin tells it when yours starts or stops and every 2 minutes in between, "
                + "with a random id and nothing about your character. \"Share anonymous stats\" turns it off."),
            new(NoteKind.Fixed, "Fights on the way to an Accursed Hoard no longer use up the time given to reach it, so fewer are left behind."),
            new(NoteKind.Improved, "With run sharing on, a boss kill or the end of a run reaches the site within half a minute instead of about five."),
        ]),
        new("0.3.114", "Through the open doors", [
            new(NoteKind.Fixed, "Walking to the Cairn, a coffer or a monster: when the way goes through a corridor this floor has closed, it's planned "
                + "again through the open doors. You could stand still for up to two minutes with the Cairn already open."),
            new(NoteKind.Fixed, "Closed in between possible traps, they're ignored only to get out: they count again as soon as a fight starts. "
                + "A landmine could hit you in the middle of it."),
            new(NoteKind.Fixed, "An Accursed Hoard dug up during a fight or a transformation is done with. You no longer walk back to where it was."),
            new(NoteKind.Improved, "Where the Cairn is before it's in sight: worked out from the floor's doors, no longer about 50 yalms off."),
            new(NoteKind.Improved, "Up to floor 100 with 80% HP or more, the way past the fewest possible traps is taken at once when there's no other."),
            new(NoteKind.Improved, "Rage used to save time waits until the Accursed Hoard in sight is dug up."),
        ]),
        new("0.3.113", "Steel for Spurge", [
            new(NoteKind.Fixed, "With only one Pomander of Steel, it's kept from the boss on 10 for Spurge on 20. Without it, Leafstorm takes half a "
                + "DPS's HP each time."),
            new(NoteKind.Improved, "Standing still between possible traps, up to floor 100: the second stop in the same place is enough to walk out. "
                + "It used to take about 14 seconds."),
            new(NoteKind.Improved, "When every way to a monster passes possible traps, up to floor 100 with 80% HP or more, the way past the fewest is "
                + "taken at once."),
        ]),
        new("0.3.112", "Two save slots, two runs", [
            new(NoteKind.Added, "A title run in each save slot. Starting on another job no longer deletes the saved run: it stays in its slot, and the new "
                + "job starts from floor 1 in the other one, once you agree to that slot being reset."),
            new(NoteKind.Added, "Back on the first job, Start carries on from its saved floor. The Run tab shows what the other slot holds."),
            new(NoteKind.Improved, "With both slots taken, a third job replaces the run on the lower floor, and asks first."),
        ]),
        new("0.3.111", "Walls, and who's asleep behind them", [
            new(NoteKind.Added, "Ranged jobs, casters and healers no longer back up into sleeping monsters: near one's reach they turn round, "
                + "to a clear spot still in range of the target."),
            new(NoteKind.Improved, "Dodges go by the attack's real size and no farther, in any direction that's open: round walls and possible traps, "
                + "out of several casts at once, and to the side without sleeping monsters when there's time."),
            new(NoteKind.Improved, "Hiding from a cast that covers the room: the way to cover is worked out step by step round the walls, or out of its range."),
            new(NoteKind.Fixed, "A walk stopped by a wall looks for a way round it and remembers the place. Low obstacles are jumped over."),
            new(NoteKind.Fixed, "Time spent hitting a monster no longer counts as being stuck: fewer needless walks over possible traps."),
            new(NoteKind.Improved, "Gazes: you fight on until the last second and a half of the cast, and one that only reaches the front is left by the side."),
            new(NoteKind.Improved, "A DPS kills what it meets until the Cairn opens. The monsters it skipped used to join the next fight."),
            new(NoteKind.Fixed, "Item Penalty: one monster at a time for every job, not just tanks."),
            new(NoteKind.Fixed, "Silver coffers stay closed during a fight and on low HP: one can blow up for 70% of your HP."),
            new(NoteKind.Added, "With the Cairn open, a coffer with no monster around it is opened when it's a short detour."),
            new(NoteKind.Improved, "A death is put down to the attack that landed, not to the monster you were hitting."),
        ]),
        new("0.3.110", "Dodges that keep walking", [
            new(NoteKind.Fixed, "Dodging a monster's move no longer stutters: the walk was stopped and started again several "
                + "times a second, so the character barely moved and often took the hit."),
            new(NoteKind.Fixed, "When the spot behind a wall can't be reached, the run to open ground is kept until the cast ends."),
            new(NoteKind.Improved, "With the Cairn open, tanks taking packs walk round the monsters on the way instead of "
                + "through them."),
            new(NoteKind.Improved, "Behind the set's clock and the Cairn open: straight there, no coffer detour."),
        ]),
        new("0.3.109", "Every client language", [
            new(NoteKind.Fixed, "On German, French and Japanese clients the job is now recognised by its English code: the ranged "
                + "pull, the Dark Knight's drain, the single target while witched and the records all work there too "
                + "(the Warrior showed up as KRG in the records)."),
        ]),
        new("0.3.108", "Moves known by name", [
            new(NoteKind.Fixed, "A monster move the game casts under another id than the bestiary's is now recognised by its name, "
                + "so its dodge, gaze turn and the defensives before it all happen (in Eureka Orthos this was the Behemoth's "
                + "meteor and the Mirrorknight's stun gaze)."),
            new(NoteKind.Fixed, "Hiding behind a wall: a slope or a step between us and the caster no longer counts as a wall."),
            new(NoteKind.Improved, "No extra monsters pulled into a fight with a dangerous one, and dangerous monsters are never "
                + "pulled in as extras."),
            new(NoteKind.Fixed, "\"You do not have that item\" after eating, when only the HQ food is in the bag, is gone."),
            new(NoteKind.Changed, "A big hit with no cast seen now logs every cast nearby, so the next fix knows what it was."),
        ]),
        new("0.3.107", "Ready for its siblings", [
            new(NoteKind.Changed, "Nothing changes in the Palace: the last Palace-only parts (hornets, accursed hoard sacks, "
                + "boss tactics) now plug into the shared core, which AutoOrthos (Eureka Orthos) runs on too."),
            new(NoteKind.Improved, "Long walks in town are made on a mount (Mount Roulette), flying where the zone allows it."),
            new(NoteKind.Fixed, "The potion's regen is recognised whatever the dungeon, so the next potion is never drunk on top of it."),
        ]),
        new("0.3.106", "A shared core", [
            new(NoteKind.Changed, "Nothing changes in game: most of AutoPalace now lives in a core shared with the deep dungeon "
                + "plugins coming next (Eureka Orthos first). Every fix to walking, fights, learning and maps will reach all of them."),
        ]),
        new("0.3.105", "Nybeth's three Resolutions, and tomestones", [
            new(NoteKind.Fixed, "Floors 91-99 no longer spend the last three Pomanders of Resolution, even when hurting: Nybeth needs "
                + "one per Corse wave. Arriving with three, the fight ends in about five minutes; with one, the Corses keep coming "
                + "back and most of those runs died."),
            new(NoteKind.Fixed, "Ah Puch (floor 140): the Resolution waits until Ah Puch himself is in the fight, instead of "
                + "wearing off on his Followers while he stands still."),
            new(NoteKind.Added, "Tomestones: between runs, Knightshopper can buy your saved tomestone list when Poetics, "
                + "Mathematics or Mnemonics reach a line you set (Settings, Tomestones; off until turned on). In Knightshopper, "
                + "add AutoPalace to the allowed plugins."),
            new(NoteKind.Changed, "The log now says why a potion keeps failing in a fight, every time the reason changes."),
        ]),
        new("0.3.104", "Rage goes on the kills", [
            new(NoteKind.Fixed, "Transformed by Rage, Lust or Resolution, the plugin no longer walks to the Accursed Hoard: the "
                + "transformation's seconds go on the enemies, and the hoard is dug up once it ends."),
        ]),
        new("0.3.103", "Under the hood", [
            new(NoteKind.Changed, "Nothing changes in game: the code is tidier, with a guide to how the plugin works and tests for "
                + "the pomander rules, the brain and the atlas, so future changes break less."),
        ]),
        new("0.3.102", "A tidier overlay", [
            new(NoteKind.Changed, "The overlay, top to bottom: the floor's badges, the set's hour, the Cairn, the job and aetherpool, potions, "
                + "hoard and floor time, the pomanders, NOW with the badges that come and go, the buffs up with their timers, the "
                + "monsters' timed moves as countdown bars, and LEARNING with the title so far and the brain's latest changes."),
            new(NoteKind.Changed, "Two rows kept for the badges and for the buffs, so the overlay no longer grows and shrinks."),
            new(NoteKind.Fixed, "Ah Puch (floor 140): Scream with a Follower still up now always brings the invulnerability up. "
                + "Its Tornado hit for 93% with Rampart up, and Rampart alone was trusted to hold it."),
        ]),
        new("0.3.101", "The way round past a few traps", [
            new(NoteKind.Fixed, "Stuck short of a monster with possible traps on every way round: the second try takes the way past "
                + "the fewest (up to three, healthy, up to floor 100) instead of six refused walks and a minute lost per spot."),
        ]),
        new("0.3.100", "Through the traps when there's no other way", [
            new(NoteKind.Changed, "No trap-free way and VBM can't find one either: up to floor 100 and with 80%+ HP, the path past "
                + "the fewest possible traps (up to three) is walked instead of handing back to VBM over and over. Past 100 still one."),
        ]),
        new("0.3.99", "Nybeth's Resolutions", [
            new(NoteKind.Fixed, "Nybeth (100): every Resolution was dropped 2 s in, because the opening Lust's 5 stacks were still on "
                + "the boss and the rule that ends Lust at 5 stacks didn't check which transformation was on. The Corse waves stayed "
                + "up. Only Lust ends on the stacks now."),
            new(NoteKind.Improved, "Nybeth under Resolution: Heavenly Judge is aimed by AutoPalace at the thickest group of live Corses, "
                + "then at the corpses so they stay down, then back to normal form."),
            new(NoteKind.Added, "From 25 minutes left in a set (or behind schedule), with two or more floors before the boss: a "
                + "Pomander of Rage for the kills the Cairn still wants (healthy only; one kept under 100, two past it)."),
        ]),
        new("0.3.98", "Community atlas", [
            new(NoteKind.Added, "Community atlas: every floor played by every installation is summed up per set of ten floors (where "
                + "monsters stand, where the Cairn appears), downloaded for the set you're on and refreshed every two hours."),
            new(NoteKind.Added, "Header badge, left of the floor: Known xN / Seen xN / New floor, how many times the community "
                + "recorded this floor's layout."),
            new(NoteKind.Fixed, "Routes through a corridor the floor doesn't have: every planned path is checked against the game's "
                + "own walls and refused when it runs into one (vnavmesh knows every corridor a floor could have)."),
            new(NoteKind.Improved, "The next monster is picked by the way there: one behind a wall counts as farther away. A way "
                + "refused (traps, a wall) gives it up at once instead of standing still for 25 s."),
            new(NoteKind.Added, "The Cairn's room is read from the floor's map from the start; while the Cairn isn't in sight its "
                + "direction steers which monsters we kill on the way."),
            new(NoteKind.Added, "Nothing in sight and the Cairn closed: off to where monsters usually stand, from the atlas."),
            new(NoteKind.Fixed, "With the Cairn open, no more pulling monsters away from a guarded coffer."),
            new(NoteKind.Changed, "The walk to the next monster shows as \"next monster\" (it said \"pack\" on every job)."),
            new(NoteKind.Added, "Echo Drops end a trap's Silence instead of waiting it out."),
        ]),
        new("0.3.97", "Healers heal themselves", [
            new(NoteKind.Changed, "Out of combat, healers heal themselves with their own spells instead of standing still waiting for HP: "
                + "Cure II / Cure, Physick, Benefic II / Benefic, Diagnosis (Paladin: Clemency, Dancer: Curing Waltz). They heal "
                + "up to the recovery goal, before any potion on floors with no natural regen."),
            new(NoteKind.Added, "Healers cast Esuna on a short debuff it can take off before the next pull."),
            new(NoteKind.Improved, "AntiStuck also sweeps a sphere the width of a body, not just a thin ray: the edge of a pillar or a "
                + "door frame the ray slipped past is seen, and steps away from a wall never aim at one."),
        ]),
        new("0.3.96", "Run plan", [
            new(NoteKind.Added, "Run plan (Settings > After a lost title run > Follow my run plan): a list of jobs with how many title "
                + "runs each plays, in order, then what to do at the end: wait outside, close the game, or close it and shut down "
                + "the PC. Each lost run counts one; when a line is done the next job's gear set goes on and a new attempt starts "
                + "from floor 1. The overlay shows where the plan stands."),
        ]),
        new("0.3.95", "Tanks stay on Nybeth", [
            new(NoteKind.Changed, "Nybeth (100) with a tank: Nybeth stays the target and the Corses fall to the job's area attacks, "
                + "none targeted on its own; Resolution still takes the waves. Tanks took 817 s there (380 s for the other roles) "
                + "killing 70 Corses a fight against 21, while Nybeth kept raising more."),
        ]),
        new("0.3.94", "No doorway ping-pong, every client language", [
            new(NoteKind.Fixed, "AntiStuck no longer goes back and forth through a doorway: VBM walked straight back to the same wall "
                + "after each step, every 5 s, for up to 48 minutes a floor (0.3.91-0.3.93, 22 floors on 10 installations). After two "
                + "steps at the same spot it walks to another monster (or the Cairn) and leaves that spot alone for a minute; the "
                + "stuck watch also counts 10 y as the same spot."),
            new(NoteKind.Fixed, "Japanese, French and German clients: every tactic matched English names (Nybeth, Corses, hornets, "
                + "Mimics...) and none fired there. Monster, status and action names are now read in English on every client."),
            new(NoteKind.Changed, "Kirtimukha with a tank: the second hornet is left only from 90% HP. Its Final Sting took 70% with "
                + "Rampart, Reprisal and Vengeance up (98% to 27%)."),
            new(NoteKind.Added, "autopalace-debug.log, next to autopalace.log: every AutoPalace line, details included. dalamud.log "
                + "fills its 100 MB in a few hours with other plugins' lines and a night's details were lost."),
        ]),
        new("0.3.93", "Only dropped coffers", [
            new(NoteKind.Changed, "The walk to coffers VBM leaves behind only goes for the ones monsters drop (turning up next to us "
                + "during a fight or just after it); the floor's own coffers are left to VBM."),
        ]),
        new("0.3.92", "No pause carried onto a boss floor", [
            new(NoteKind.Fixed, "A coffer walk started just before the Cairn kept VBM paused on the next floor: floor 80 was fought "
                + "against Gudanna with VBM paused, and lost. Every pause that exploring makes (coffers, pack seeks, steps away from "
                + "walls, walks out of a stuck spot, lures) now ends with its floor, and none survives on a boss floor."),
        ]),
        new("0.3.91", "AntiStuck badge first", [
            new(NoteKind.Changed, "The AntiStuck badge is the overlay's first badge, always there and always the same width, so the "
                + "badges after it never move; how many times it got out of a wall on this floor is in its tooltip."),
        ]),
        new("0.3.90", "AntiStuck: walls and trap circles", [
            new(NoteKind.Added, "AntiStuck: the game's own collision, sixteen rays around the character. Pressed against a wall for 1.5 s "
                + "(was 5), it steps a few yards to the most open side, towards the Cairn when it's open, never across a possible "
                + "trap, a wider step each time the same wall comes back. Stepping back and walking off when stuck never aim inside "
                + "a wall or a pillar any more."),
            new(NoteKind.Added, "The overlay's AntiStuck badge: the nearest wall live (green, amber under 3 y, red under 1 y), "
                + "\"stepping out\" while it steps away from one, and how many times on this floor."),
            new(NoteKind.Fixed, "After a Pomander of Sight only the traps it shows count for our own walks: the possible-trap "
                + "circles kept every way closed (floor 35: 13 minutes in a 5-yard box with the Sight already used)."),
            new(NoteKind.Fixed, "A potion drunk during an animation lock is queued by the game: it was logged as refused. It now "
                + "counts as drunk, and a real refusal logs the potions' recast (15 s)."),
        ]),
        new("0.3.89", "Unstuck walks, boss potions, Nybeth and Spurge", [
            new(NoteKind.Fixed, "Stuck twice at the same spot (VBM steering for a monster it can't reach): that monster is skipped for the "
                + "floor and we walk to the next safe one ourselves, or to the Cairn if it's open. Floor 133 lost seven minutes to "
                + "this and the set ran out of time on 140."),
            new(NoteKind.Fixed, "Boss fights: the potion that keeps the regen going is drunk under 80% HP, not 97%. Kept on its recast "
                + "all fight, it couldn't be drunk at 42%, 25% and 10% against Nybeth (floor 100, twice)."),
            new(NoteKind.Changed, "Nybeth with a tank: the boss stays the target and Corses die once they're in reach, no walking after "
                + "each one (tanks took 635 s there against 290 s for the other roles)."),
            new(NoteKind.Fixed, "Spurge (20): no Lust (8 deaths in 150 fights with it, 1 in 85 without), and every role but a tank "
                + "steps out of the hornets' reach before each Final Sting on the boss floor too."),
            new(NoteKind.Added, "A potion before a hornet's Final Sting when HP is under 75%, and a refused potion now logs when it's ready again."),
        ]),
        new("0.3.88", "Shared tuning, Kirtimukha, Cairn walks", [
            new(NoteKind.Added, "The emergency HP (when emergency pomanders go up) and a tank's pack size are now shared: every set "
                + "blends what you learned on your own runs with what other players learned. Theirs weighs like ten floors and "
                + "yours like the floors you played there, so a new player starts from the community and an experienced one "
                + "keeps to its own."),
            new(NoteKind.Changed, "Shared knowledge is downloaded every two hours (was four)."),
            new(NoteKind.Fixed, "With the Cairn open, a fight that ends no longer leaves VBM hunting the next monster in the room: its mode "
                + "goes back to the Cairn as soon as nothing is on us (floor 119: it walked over to two Seedlings instead of the Cairn)."),
            new(NoteKind.Changed, "Kirtimukha (120) with a tank: one hornet of each pair dies, the other is always left to its Final "
                + "Sting; only HP under 78% (the sting takes 70%) sends us after it too. Waiting for a defensive to be ready sent us "
                + "after both, and the sting landed anyway."),
            new(NoteKind.Improved, "With no trap-free way somewhere, a way past one possible trap spot that wakes no sleeping monster is "
                + "taken before leaving it to VBM, which walks right past them."),
        ]),
        new("0.3.87", "Ah Puch, leaderboards, title run only", [
            new(NoteKind.Fixed, "A tank with five or more monsters on us uses Witching at once, whatever the HP (floor 134: two became "
                + "eight with nothing pulled in, and Witching waited for the HP to drop)."),
            new(NoteKind.Fixed, "Ah Puch (140) and Ixtab (40): when the boss casts Scream with an add still up, the add's Tornado "
                + "follows (72-100% of max HP) while Scream's Fear stops every action. Tanks now put their defensives and, if needed, "
                + "the invulnerability up during the Scream cast (community data: 5 tank deaths in 23 Ah Puch fights, all to Tornado)."),
            new(NoteKind.Changed, "Tisiphone (150): her Zombies are no longer chased across the room. One dies once it reaches us, "
                + "the rest are left to her Blood Rain, and the time goes on the boss (fights took 15-20 minutes)."),
            new(NoteKind.Added, "Overlay: a Leaderboards button (bottom right) with each job's three best title runs from every "
                + "player, one per player and anonymous; yours is marked \"You\". Jobs with no runs say \"No data\". A fixed-size window that "
                + "shows everything at once, with a refresh button on the right of the header."),
            new(NoteKind.Changed, "Shorter play-style names: Direct (only what opens the Cairn), Level, Clear, Pull 2, Pull 3. The plan "
                + "line is short tags: proven / trial, level cap, danger near, behind time, overdue, 101+: Cairn only, packs."),
            new(NoteKind.Changed, "Settings: \"Careful experiments on the title run\" and \"Experiment on practice runs\" are gone (always on), "
                + "and so is the \"practice uses slot 2\" note."),
            new(NoteKind.Changed, "Only the title run is played now: no more practice sets to farm aetherpool or potsherds. With fewer "
                + "Sustaining Potions than the minimum to start a set it stops and says so. The farming setting and the aetherpool "
                + "sliders are gone, and only the title run's save slot is used."),
            new(NoteKind.Fixed, "Tank packs: the pull no longer drops to one at a time as soon as a pack is touched. Only a monster "
                + "that really breaks packs does it now (one death in fifteen meetings, or under half HP on average, or three players "
                + "killed); before, any monster that had ever killed us once counted, the Palace Sprite included."),
            new(NoteKind.Improved, "Overlay: it no longer jumps up and down as badges and timers come and go. It grows at once and "
                + "shrinks only after six seconds, with the buttons kept at the bottom."),
            new(NoteKind.Added, "The floor maps now record the monsters that join a fight on their own: how far away they were, "
                + "whether they were wandering, and when. The log says it too (\"... joined the fight on its own from 18y away\")."),
        ]),
        new("0.3.86", "Safer tank pulls, Kirtimukha, pomander cards", [
            new(NoteKind.Changed, "Overlay: pomander cards are taller, with a bigger icon and the name under it."),
            new(NoteKind.Changed, "The Cairn gauge has eight notches: floors 82, 89 and 96 needed 7 kills, floor 95 needed 8, and the 8th "
                + "kill always opens it (the Cairn's stage reaches the top a notch a kill). Floor 116 opened on the 2nd: the "
                + "stretch where it can open now starts there."),
            new(NoteKind.Added, "Overlay: a pomander's card glows for a moment when one is gained (green) or used (its own colour)."),
            new(NoteKind.Fixed, "In a fight, no more walking up to a far target with sleeping monsters around it (floor 108: a Ladybug "
                + "38 y off brought three more, five on us): a closer one in the fight goes first, or we wait for it to come."),
            new(NoteKind.Fixed, "Kirtimukha (120) with a tank: the second hornet is left to its Final Sting only with HP at 85%+ and a "
                + "defensive ready, otherwise both die (a Dark Knight took 70% of its HP from each sting, down to 18%); and "
                + "Rampart or the big defensive goes up 4 s before a sting on the hornet's clock, since a stun hides the cast."),
            new(NoteKind.Fixed, "Tanks pull nothing more in under Item Penalty (no potions to fall back on), while a monster is "
                + "berserk, or under 85% HP with a big defensive on cooldown (floor 128: HP down to 1%, Living Dead saved it)."),
        ]),
        new("0.3.85", "Exact Cairn counts, Abyssal Drain as a heal, pomander cards", [
            new(NoteKind.Changed, "On a boss with a Pomander of Lust still to use, the main-stat potion waits until the Lust is over "
                + "(or the boss is under 20%)."),
            new(NoteKind.Changed, "The Cairn gauge has six notches and marks the stretch from the third kill: a Cairn opens at a "
                + "random 3 to 6 kills (5 most often over 20 floors), whatever the number of monsters or a Flight."),
            new(NoteKind.Fixed, "Kills are counted for every monster in the fight, not only the ones targeting us (a floor counted 2 "
                + "where the Cairn said 5), and never fewer than the Cairn's own count."),
            new(NoteKind.Fixed, "Tanking a pack in one spot no longer counts as being stuck once the fight ends: it used to give up "
                + "the floor's coffers, walk off and sometimes spend a Pomander of Sight or Safety (floors 43-49)."),
            new(NoteKind.Changed, "The tank stops pulling extra monsters in once the Cairn is open."),
            new(NoteKind.Changed, "Overlay: Raising ready sits in the buff row with Steel and Strength, not among the badges."),
            new(NoteKind.Improved, "Overlay: the floor's active effects (Affluence, Flight, Sight, the hoard...) are compact chips with an "
                + "icon each, the full story on hover."),
            new(NoteKind.Improved, "Overlay: pomanders are mini cards grouped by theme, with a pip per one held and a glow on Steel, "
                + "Strength and Raising when we have them."),
            new(NoteKind.Improved, "Dark Knight: Abyssal Drain is kept as a heal instead of going out (or its recast to Carve and Spit) at "
                + "full HP: it drains below 55% HP with 2+ monsters on us, below 45% with one. Bosses keep VBM's own use."),
            new(NoteKind.Improved, "The Cairn gauge counts kills exactly: every monster moves the Cairn the same (kill 1, 2, 3 show as "
                + "3, 5, 6, then +1 a kill), and the floor opens it at a hidden 3-6 kills."),
        ]),
        new("0.3.84", "A new overlay", [
            new(NoteKind.Fixed, "Every hornet in the fight shows its Final Sting countdown in the overlay, repeating every 22 seconds "
                + "(some had none, and it vanished after the first sting). A boss's hornets (Spurge, Kirtimukha) count down "
                + "to their own sting, about 26 seconds after they spawn."),
            new(NoteKind.Improved, "While the Cairn is still closed, every job heads for the monsters near it or on the way there "
                + "rather than just the closest one, so the walk is short once it opens. Tanks weigh it in when picking the next group."),
            new(NoteKind.Added, "The overlay has a gauge for the Cairn: a notch per kill the last floor's Cairn needed, lit kill by kill, "
                + "full and glowing once it's open. It replaces the \"Cairn open\" badge."),
            new(NoteKind.Changed, "The set clock in the overlay is a matching gauge that drains through the hour, a notch per floor, "
                + "and pulses in the last ten minutes."),
            new(NoteKind.Changed, "The overlay's details are compact tiles now: job, aetherpool arm and armor (with a bar to 99), "
                + "Sustaining Potions, the Accursed Hoard and the pace, and in Learning the style on this set and the emergency HP "
                + "(the brain's counts and the last floor's score are gone from it). Steel and Strength show as chips with a ring "
                + "that empties as they run down. The overlay's \"Window\" button is called \"Settings\", which is what it opens. The floor is a badge "
                + "next to the phase, and what we're doing is a card: an icon, the step, and the plan as a small pill with its reason."),
        ]),
        new("0.3.83", "More damage", [
            new(NoteKind.Improved, "Tanks pull four at once on any floor when HP is 85% or more and both big defensives are ready, "
                + "three with one of them on cooldown."),
            new(NoteKind.Improved, "Floors 101-140: a Pomander of Strength when the set clock runs late (Maygi's handbook: Strength "
                + "is for catching up on time)."),
            new(NoteKind.Added, "Main-stat potions (Gemdraughts, Tinctures of the job's own stat) on bosses, on packs of three or more "
                + "past floor 50, and in any fight while the set clock runs late. Bring some."),
            new(NoteKind.Added, "Floors 171-179: Sight instead of Safety, and with two or more monsters on us a landmine close by is "
                + "walked onto so it takes 80% of their HP (Maygi's handbook). Only from 85% HP, never with a dangerous monster in the fight."),
            new(NoteKind.Improved, "Kirtimukha with a tank: one hornet dies, the other is left to its Final Sting (it dies of it) and "
                + "the target stays on the boss."),
            new(NoteKind.Fixed, "Past floor 100 a hornet's Final Sting is met with Rampart and the big mitigation (it took 70% on floor "
                + "120); the invulnerability only goes up if the hit would still be lethal through them."),
            new(NoteKind.Added, "\"Stop after this set\" shows which floor the run stops after, and turns into \"Keep going\" to take it back."),
            new(NoteKind.Changed, "A tank's pack is three or more, never two (two count as single target for VBM's rotations): a set "
                + "that went badly takes three only with both big defensives ready, else one at a time."),
            new(NoteKind.Changed, "No monster is pulled into a tank's pack while a dangerous one (an Ahriman and its petrifying gazes, "
                + "floor 132) is in the fight."),
            new(NoteKind.Fixed, "The Ahriman's Level 5 Petrify (131-140) is a cone in front of it, not a gaze: we get behind it instead "
                + "of turning away, and the interrupt and stun are kept for it rather than spent on its Stone (attempt 34 died petrified on 134)."),
        ]),
        new("0.3.82", "Packs by default", [
            new(NoteKind.Improved, "Tanks take packs on every ordinary floor, 1 to 199: one at a time was 20-40% slower per floor than "
                + "melee and ranged. A death in a set brings it down to two at a time there, a second one to one at a time."),
            new(NoteKind.Improved, "Tanks head for the next group of sleeping monsters instead of a lone one closer by, when the group "
                + "is not much farther and has nothing dangerous in it."),
            new(NoteKind.Improved, "Past floor 100 a tank pulls two at most while Rampart or its big mitigation is on cooldown."),
        ]),
        new("0.3.81", "Packs past 100", [
            new(NoteKind.Improved, "Tanks fighting fewer monsters than they can hold pull the nearest safe sleeping monster in with their "
                + "ranged attack (never dangerous ones, Wraiths or Mimics), keeping at it for a few seconds while the global cooldown rolls."),
            new(NoteKind.Improved, "Tank packs no longer stop at floor 99: each set from 101 opens only after the set before went well "
                + "with packs (no deaths, lowest HP 65% or more on average), and a death closes it again."),
        ]),
        new("0.3.80", "Packs that gather", [
            new(NoteKind.Improved, "Tanks taking packs walk straight through sleeping monsters instead of going round them or sneaking "
                + "past, so a pack actually forms. Dangerous monsters and Wraiths are still gone round."),
            new(NoteKind.Fixed, "Dodging a monster's AoE plans one path instead of a new one every tick: the walk out of the Palace "
                + "Lion's Cry crawled. Cry counts as a wide one now (more room, Sprint if ready)."),
            new(NoteKind.Improved, "Gudanna and Dendainsonne: Lust at 25% of the boss's HP, so the stacks are up before Ecliptic Meteor."),
        ]),
        new("0.3.79", "Beat the clock past 140", [
            new(NoteKind.Improved, "Floors 141-199: a Pomander of Strength on every floor while two or more are left (the last stays for "
                + "the boss). The WAR ran out of time on Tisiphone after 43 minutes on 141-149, three quarters of it fighting."),
            new(NoteKind.Improved, "Tisiphone (150): the Fanatic Succubus is no longer chased, only the Zombies die first. She eats the "
                + "Succubus for the HP it has left, so hitting her instead loses nothing and saves the running between dodges."),
            new(NoteKind.Added, "A fight that makes no progress writes down distance, height, statuses and what VBM and vnavmesh are "
                + "doing, to find out why the WAR stood still for 23 minutes on floor 71."),
        ]),
        new("0.3.78", "Stand still and leave", [
            new(NoteKind.Improved, "After a boss it no longer starts walking to the exit while it waits to leave the duty."),
        ]),
        new("0.3.77", "Out after every boss", [
            new(NoteKind.Improved, "After every boss it leaves the duty a few seconds in and goes on through the Entry Point from the "
                + "lobby (about 17 seconds to the next floor), instead of walking to the Cairn in the boss room."),
        ]),
        new("0.3.76", "No long walks after a boss", [
            new(NoteKind.Improved, "After any boss, if the way to the next floor's Cairn isn't done in 20 seconds it leaves the duty "
                + "instead (the set is banked) and comes back in from the save."),
        ]),
        new("0.3.75", "Always the quick way out", [
            new(NoteKind.Improved, "After a boss that ends the trip it always leaves the duty a few seconds in, near exit or not."),
        ]),
        new("0.3.74", "Out the quick way", [
            new(NoteKind.Improved, "After a boss that ends the trip (floor 100 and the like), it leaves the duty a few seconds in instead "
                + "of walking to a far exit or waiting 45 seconds: the set is already banked. An exit right next to us is still walked to."),
        ]),
        new("0.3.73", "Just turn around", [
            new(NoteKind.Improved, "Gazes (Palace Pot and the like): a short step away turns our back to the caster, instead of running "
                + "five yards back. We stay in melee range for the fight right after."),
        ]),
        new("0.3.72", "Quicker back on its feet", [
            new(NoteKind.Fixed, "The tank's pull size reads the real cooldowns of Rampart and the big defensive: it flapped between "
                + "three and one every few seconds during the GCD."),
            new(NoteKind.Fixed, "Packs past floor 50 open after five good packed floors in the set before (older floors weigh a bit "
                + "less, and five came to 4.9, just short)."),
            new(NoteKind.Improved, "Faster out of a stall: two steps back instead of three, 5s apart, and after 20s near the same "
                + "spot (was 45) it walks off, to the nearest monster when there's no Cairn or coffer to go to."),
        ]),
        new("0.3.71", "Packs pull by pull", [
            new(NoteKind.Improved, "A tank's pack size adapts pull by pull: four on floors 1-50 with HP near full and Rampart plus "
                + "the big defensive ready, three normally, one at a time under 60% HP or with both defensives on cooldown."),
            new(NoteKind.Fixed, "Packed floors are counted from the first pull of the floor: floors 42-45 had been missed, so 51-60 "
                + "stayed closed. A set now opens after five good packed floors in the one before."),
            new(NoteKind.Improved, "One Wraith at a time: with two or more around, pulls go one monster at a time. Scream's AoE is "
                + "too wide to walk out of."),
            new(NoteKind.Fixed, "Backing off after a pull (or pulling a fight away from sleepers) retraces the exact steps we walked "
                + "and never goes back past a sleeping monster: it used to wake the one it had just snuck by."),
        ]),
        new("0.3.70", "Wraiths don't get to Scream", [
            new(NoteKind.Fixed, "With a Wraith (or anything with Scream) in the fight, the tank's Interject waits for Scream "
                + "instead of going on the Mimic's Infatuation, and Low Blow stuns Scream when Interject is on cooldown. Scream's "
                + "Terror took every action away, pomanders included, in a pack of six and HP fell to 8% (floor 45)."),
            new(NoteKind.Improved, "Holmgang and the other invulnerabilities go up only when the incoming hit could actually "
                + "take what's left (or under 70% when the hit isn't known yet): Holmgang had gone up at 92% for Water."),
            new(NoteKind.Improved, "Tank packs pause while Amnesia (abilities unavailable) is on and couldn't be cleansed: no "
                + "packs without defensives."),
        ]),
        new("0.3.69", "Tanks use their cooldowns", [
            new(NoteKind.Improved, "Tank defensives on every pack: Rampart with two or more on us (or a 30%+ hit, or one under 60%), "
                + "the job's big one when Rampart is down and it gets worse, Reprisal with two or more in its reach, Thrill of "
                + "Battle under 50%, the short one on packs too. The Warrior had used two Rampart and two Reprisal in 230 fights."),
            new(NoteKind.Improved, "A tank taking packs uses Witching only once the HP is really going: under 50% with four or more "
                + "on us, under 40% with three."),
        ]),
        new("0.3.68", "Packs that actually AoE", [
            new(NoteKind.Fixed, "Tank packs: a dangerous monster somewhere on the floor (nearly every floor) no longer turns them off, "
                + "and they're always three: VBM's tank rotations only go AoE from three targets (the Warrior hadn't used one AoE "
                + "move all run)."),
            new(NoteKind.Fixed, "A tank taking packs uses Witching only on four or more, or three with HP under 60%, instead of on "
                + "every pack."),
        ]),
        new("0.3.67", "Tanks take the pack", [
            new(NoteKind.Improved, "Tanks on floors 1-50 take whole packs of up to three and AoE them instead of pulling one at a time "
                + "(no pulling out, no pull-away). Past 50 the brain opens set after set, two at a time first, only after the set "
                + "before went well with packs; a death or low HP closes it again."),
            new(NoteKind.Improved, "Boxed in by possible-trap circles with no Safety: a Sight is used, so the circles go for the rest "
                + "of the floor (floor 25 lost two minutes stepping back)."),
            new(NoteKind.Added, "Option: close the game's Deep Dungeon character info window a few seconds after each floor starts "
                + "(off by default)."),
        ]),
        new("0.3.66", "Nothing kept for later when dying", [
            new(NoteKind.Fixed, "Under half HP the last Pomander of Steel goes on any floor, and past floor 100 the last Rage is the "
                + "last resort with two on us (or one under 40%), whatever was kept for 181-189: floor 128 (MCH) died at 25% against "
                + "a Mimic, a Basilisk and an Urolith with both in the bag."),
            new(NoteKind.Fixed, "A coffer we were walking to when a monster jumped us is gone back for after the fight, instead of "
                + "being forgotten."),
        ]),
        new("0.3.65", "No walking through traps", [
            new(NoteKind.Fixed, "When no trap-free way exists, AutoPalace no longer walks a path past several possible traps (floor 105: six "
                + "of them, a landmine took 57% of our HP): VBM, which steers around them, gets another go. Only a path past one spot "
                + "at most, or a set running out of time, is walked."),
            new(NoteKind.Added, "Overlay: countdowns for the monsters we pulled that use a move a set time into the fight (blow-ups, "
                + "enrages, draw-ins), yellow under 10 s, red under 5, green when witched."),
        ]),
        new("0.3.64", "Rage runs free", [
            new(NoteKind.Improved, "Under Rage (the manticore) nothing is walked round: no detours past sleeping monsters, no sneaking past "
                + "sound aggro, and VBM pulls whatever it meets."),
            new(NoteKind.Improved, "Amnesia (no abilities) is always cleansed with Serenity, even the last one: VBM's openers stall on it."),
            new(NoteKind.Changed, "The floor time limit before heading straight for the Cairn is now 3:00 (it was 3:30)."),
        ]),
        new("0.3.63", "VBM only", [
            new(NoteKind.Changed, "BossModReborn is no longer supported: its December 13 update removed its rotations, so with it AutoPalace "
                + "moved but never attacked (thanks for the report). It's now a blocking conflict: disable or uninstall it and use VBM "
                + "(BossMod, veyn's repository), which AutoPalace is built and tested on."),
        ]),
        new("0.3.62", "Nybeth, one add at a time", [
            new(NoteKind.Fixed, "Nybeth (100): every Resolution in the bag can be used, one a wave (a once-a-floor rule kept two of three "
                + "in the bag, and the third wave got nothing). The Lust goes in at the pull for its stacks on Nybeth when "
                + "Resolutions are there for the waves, on a wave only when there are none."),
            new(NoteKind.Fixed, "Boss adds: the add we're on stays the target until it dies (VBM's own targeting kept swapping between "
                + "them), and a Machinist hits them single target, one at a time."),
            new(NoteKind.Improved, "3:30 on a floor and the Cairn open: straight there at once, no coffer on the way; still closed, "
                + "only what opens it."),
        ]),
        new("0.3.61", "Frogs, potions and the clock", [
            new(NoteKind.Improved, "Everything on us witched: no pull-away or backing off (nothing to run from), and a Machinist fights "
                + "single target, one at a time (Bard and Dancer keep their AoE)."),
            new(NoteKind.Improved, "The last Pomander of Serenity is kept for a no-items floor, so the Sustaining Potions can be drunk; "
                + "other enchantments take one only with two in the bag."),
            new(NoteKind.Improved, "3:30 on an ordinary floor: no more coffers or extra pulls, straight for the Cairn."),
        ]),
        new("0.3.60", "A Raising remembered", [
            new(NoteKind.Fixed, "An armed Pomander of Raising is remembered across a plugin reload: a reload mid-set forgot it, and a "
                + "second and third Raising went in on the same set (floors 62, 65, 66)."),
            new(NoteKind.Fixed, "Standing still in front of the monster VBM picked, out of a fight (MCH: its pre-pull Reassemble refused "
                + "over and over): AutoPalace opens the fight itself with the job's ranged shot."),
        ]),
        new("0.3.59", "Coffers with nobody around", [
            new(NoteKind.Improved, "Any coffer within 30 y with no monster asleep around it or along the way is opened: when VBM isn't "
                + "getting any closer to it, AutoPalace walks there itself (only by a trap-free way; above floor 180 only within 15 y)."),
            new(NoteKind.Improved, "Two monsters asleep around a coffer now count as guarding it (it was three): pulled out from range, "
                + "or the coffer is left, instead of VBM walking in."),
            new(NoteKind.Improved, "A gold coffer with a pomander we have 3 of: one of ours is used and the coffer opened again only when "
                + "that isn't a waste; otherwise it's left at once."),
            new(NoteKind.Improved, "With the aetherpool at 99/99, silver coffers are left alone."),
            new(NoteKind.Fixed, "The coffer walk always hands VBM back before a fight, a recovery hold, a pull or the hoard."),
        ]),
        new("0.3.58", "Coffers, every one", [
            new(NoteKind.Improved, "Fortune and Affluence: one of them is used on every floor (Fortune on a floor of kills, Affluence when we go "
                + "straight for the Cairn), never both. Alteration is never used."),
            new(NoteKind.Added, "Overlay: an \"Active\" line under the badges lists what is in effect on this floor: more coffers, fewer monsters, "
                + "coffers from kills, no traps, map revealed, enchantments off, an Accursed Hoard."),
            new(NoteKind.Fixed, "Coffers dropped by monsters are always opened: if one is still there a few seconds after a fight, "
                + "AutoPalace walks over and opens it."),
        ]),
        new("0.3.57", "A tidier overlay", [
            new(NoteKind.Improved, "Overlay: the footer line (potions, attempt, best floor, floors today) and the last-event line are gone, "
                + "and the danger warning under the pomanders isn't repeated (the Danger badge shows it)."),
            new(NoteKind.Improved, "The time on this floor moved from the set bar to the start of the Pace line."),
            new(NoteKind.Fixed, "The plan's reason no longer repeats itself (\"level 60 is enough, level 60 is enough\") after a re-plan; "
                + "at level 60 it just says \"level cap\"."),
        ]),
        new("0.3.56", "The real target thief", [
            new(NoteKind.Fixed, "VBM always runs its built-in \"VBM Multibox\" preset next to ours when its AI is on, and that preset's AutoTarget "
                + "retargets to the closest enemy all the time. While AutoPalace runs it's set to retarget only when there's no target "
                + "(given back when AutoPalace stops), so the target AutoPalace holds stays put. 0.3.55's every-half-second preset reset is gone."),
        ]),
        new("0.3.55", "The held target really holds", [
            new(NoteKind.Fixed, "The target kept jumping between monsters because VBM was running a second preset next to ours (\"VBM Multibox\"), "
                + "with its own auto targeting. In a fight AutoPalace now checks every half second and puts its own preset back alone "
                + "(and logs which other preset was on)."),
            new(NoteKind.Improved, "While a target is held, VBM's own target picking (AutoTarget) stays passive: who dies first is AutoPalace's call."),
            new(NoteKind.Fixed, "A floor finished while the plugin reloaded on the Cairn (an update landing there) kept its record and map; "
                + "before, it went missing from the history and the community atlas."),
        ]),
        new("0.3.54", "Buffs on their own line", [
            new(NoteKind.Improved, "Steel and Strength are no longer badges: a Buffs line under the aetherpool shows what's up and the time left."),
        ]),
        new("0.3.53", "The target stays put, killers first", [
            new(NoteKind.Fixed, "With two or more on us the target still jumped between them every other shot. AutoPalace now keeps its own pick "
                + "and puts it back whenever something else moves the target."),
            new(NoteKind.Improved, "Monsters that blow up, heal the others or can knock us out are picked first and stay the target until they're dead."),
        ]),
        new("0.3.52", "More to see on the overlay, no warm-up sets", [
            new(NoteKind.Added, "New overlay badges: the target held with two or more on us, a dangerous monster close by, Steel and Strength "
                + "with their time left, the Cairn open, times stuck on this floor, and rooms revealed (the floor map for the community atlas). "
                + "A Pace line shows this attempt's average floor time, its slowest floor and how often it got stuck."),
            new(NoteKind.Improved, "No more warm-up sets before the first title run: the brain already starts from what the community has learned. "
                + "Aetherpool farming stays."),
        ]),
        new("0.3.51", "One target means one target", [
            new(NoteKind.Fixed, "With two or more monsters on us the job rotation kept picking its own target for each action (VBM's Targeting: Auto), "
                + "so the shots alternated between them even with the target held. While a target is held, the rotation now uses ours (Manual)."),
        ]),
        new("0.3.50", "Floor maps for the community atlas", [
            new(NoteKind.Improved, "Every floor now records its layout: the 5x5 room grid with its connections and Cairns, the rooms walked "
                + "through and when, where each monster stood (and whether it wandered or fought), and where the Cairns and coffers were. "
                + "It goes to the site with the floor stats (anonymous, same switch in Settings). From many floors and players this builds "
                + "an atlas of where things spawn and how long each way takes, to plan faster and safer routes."),
        ]),
        new("0.3.49", "Quieter floor plan", [
            new(NoteKind.Improved, "The floor plan (\"Steady: level up, then the exit ... level N is enough\") is written only when it changes, not on every floor."),
        ]),
        new("0.3.48", "Steel and Strength back on the low-floor bosses", [
            new(NoteKind.Fixed, "0.3.46 took too much away: bosses 10-40 get Steel again even if it's the only one, and Steel and Strength both go "
                + "on every boss from a stack of two. Emergency Steel under low HP works on every floor again (on a boss even the last one). "
                + "The low floors' ordinary monsters still don't get them."),
        ]),
        new("0.3.47", "Steel back on the early bosses", [
            new(NoteKind.Fixed, "Steel goes up again before every boss from a stack of two: floor 20 (Spurge) took three Leafstorms for 55-67% "
                                + "of max HP without it and the run ended there. Strength stays for floor 50 onward."),
        ]),
        new("0.3.46", "Steel and Strength saved for later", [
            new(NoteKind.Improved, "No Steel or Strength for dangerous monsters before floor 51, none on the bosses of 10-40, and no emergency "
                                + "Steel before floor 31: they're worth far more past 50 (a fourth one is still used rather than lost)."),
        ]),
        new("0.3.45", "Running to the monster we attack", [
            new(NoteKind.Improved, "Walking slowly past sound-aggro monsters no longer applies to the one being attacked or pulled: it runs there."),
        ]),
        new("0.3.44", "Faster pulls, Nybeth's Corses stay down", [
            new(NoteKind.Improved, "The pull out of a group only happens with three or more monsters together, and gives up sooner when it can't "
                                + "get there (it cost about 9s a floor, and almost half the tries were given up)."),
            new(NoteKind.Improved, "Nybeth: after Resolution kills a Corse wave, Heavenly Judge goes on their corpses so they stay down (the guides' "
                                + "way), then back to normal form for the boss. No second Resolution spent on the corpses."),
        ]),
        new("0.3.43", "Three Resolutions kept for Nybeth", [
            new(NoteKind.Fixed, "Floors 91-99 spent every Pomander of Resolution (seven on one run), and Nybeth's Corses kept getting up for a "
                                + "15-minute fight that wore the run down on floor 100. Three are now kept for the boss, one per Corse wave."),
        ]),
        new("0.3.42", "Ranged pull: closer when out of sight", [
            new(NoteKind.Fixed, "Tanks and melee: when the game turns the ranged shot down although it's ready (no line of sight), it steps "
                                + "5y closer and shoots again instead of giving up after three tries."),
        ]),
        new("0.3.41", "Pulls past trap spots", [
            new(NoteKind.Fixed, "Pulling a monster out of its group stood still when every way to it crossed a possible trap (44 re-plans in 9s): "
                                + "it now walks the path up to the first trap, which is usually close enough for the shot."),
            new(NoteKind.Improved, "Pulling away: when the monster catches up before the spot, it keeps going until it's clear of the sleeping ones."),
        ]),
        new("0.3.40", "Pulling away actually walks", [
            new(NoteKind.Fixed, "Pulling away from sleeping monsters stood still: the walk was dropped as soon as the fight started. It now walks "
                                + "there and waits for the monster to come, as long as it keeps coming."),
            new(NoteKind.Fixed, "In a fight it no longer walks over to a monster still asleep (VBM picking one after a kill): the ones awake first."),
        ]),
        new("0.3.39", "Pull from range and back off", [
            new(NoteKind.Improved, "Tanks and melee pull a monster out of its group with their ranged attack (Lightning Shot, Shield Lob...) instead of "
                                + "walking up to it, then back off along the way they came and let it come. Monk, with none, leaves packed coffers as before."),
            new(NoteKind.Fixed, "Pulling away from sleeping monsters: it starts only once ours is on us, and at the spot it waits for the monster "
                                + "instead of walking straight back next to the sleepers."),
        ]),
        new("0.3.38", "Resolution on 91-99", [
            new(NoteKind.Improved, "Floors 91-99, the deadliest set in the community data: with two or more on us, or one that has us under 60%, "
                                + "Pomander of Resolution (everything there is undead and dies in a hit or two, Maygi). One is kept for Nybeth unless HP is critical."),
        ]),
        new("0.3.37", "Target priority from the handbook", [
            new(NoteKind.Improved, "Every job, two or more monsters on us: the target is chosen by danger instead of VBM's closest-first. First the timed "
                                + "killers near their mark (blow-ups, enrages, draw-ins), then monsters that heal the others (Wamoura), then what hurt us "
                                + "before or the bestiary flags, then the one closest to dying. Witched monsters and Ice Spikes come last."),
            new(NoteKind.Improved, "A new pick needs a clear lead over the current target, so it doesn't flip back and forth."),
        ]),
        new("0.3.36", "Slimes and Bombs: killed in time", [
            new(NoteKind.Fixed, "Slimes and Bombs that blow themselves up on a timer are the target from the moment they join, for every job, "
                                + "and the target stays on them. Still healthy 10s before the mark: Witching (a frog can't blow itself up), or Rage."),
            new(NoteKind.Fixed, "No more stepping out of their blast: the Slime's reaches about 60y and floor 115 died stepping a few yards."),
        ]),
        new("0.3.35", "Transformed: no coffers, no waiting", [
            new(NoteKind.Fixed, "Under Rage, Lust or Resolution coffers can't be opened: VBM is told to leave them until the transformation wears off."),
            new(NoteKind.Fixed, "No HP recovery wait while transformed: the transformation's minute goes on the monsters, not on standing still."),
        ]),
        new("0.3.34", "Fights drawn to clear ground", [
            new(NoteKind.Improved, "A fight that starts next to sleeping monsters is pulled back the way we came: ground walked a moment ago, "
                                + "reachable and clear of monsters, instead of a guessed spot that could be in the next room (up to 5 times a floor)."),
            new(NoteKind.Improved, "Three or more monsters asleep within 25y: one pull at a time. With two allowed, VBM could pick a second one "
                                + "out of the same room mid-fight."),
            new(NoteKind.Added, "Ranged jobs and healers pull any monster with others asleep next to it from range, clear of the others, "
                                + "instead of walking up to it."),
        ]),
        new("0.3.33", "Pulling out of a pack, unstuck", [
            new(NoteKind.Fixed, "Pulling one monster out of a coffer's pack no longer stands still behind a wall: it walks toward the monster along "
                                + "the real path and pulls as soon as it's in reach and clear of the others, or leaves the coffer after 5s without getting closer."),
            new(NoteKind.Fixed, "Time spent recovering HP doesn't count against the pull; the same monster stays the target until it's pulled."),
            new(NoteKind.Fixed, "The coffer-by-the-Cairn walk skips coffers guarded by three or more sleeping monsters (floor 86: six on us at once)."),
        ]),
        new("0.3.32", "Coffers in a room full of monsters", [
            new(NoteKind.Added, "Three or more monsters asleep around a coffer: ranged jobs and healers pull them out one at a time from about 20y away, "
                                + "clear of the others' reach, instead of walking in and waking the whole room."),
            new(NoteKind.Added, "Tanks and melee, which have no ranged pull the game takes reliably, leave such a coffer alone."),
        ]),
        new("0.3.31", "Ranged: one target at a time", [
            new(NoteKind.Fixed, "Ranged jobs and healers with two or more monsters on them no longer flip between targets and run back and forth: "
                                + "VBM picked the closest one every frame and kited away from whichever it was. Now the target sticks until it's dead, "
                                + "the one with the least HP first."),
        ]),
        new("0.3.30", "The rest of Maygi's handbook", [
            new(NoteKind.Added, "Slimes and Bombs that blow themselves up on a timer: it steps out of reach just before the mark if they're still alive."),
            new(NoteKind.Added, "The Wisent's draw-in at 30 seconds (171-180): Arm's Length or Surecast just before it."),
            new(NoteKind.Added, "Imps' Ice Spikes (151-160): physical jobs hit something else or hold off until they wear off."),
            new(NoteKind.Improved, "The Godfather (190): Lust in its row of Saps, never at the pull."),
            new(NoteKind.Improved, "Serenity also lifts Gloom past floor 170; from 171 Flights are kept for 186-188 and 196-198."),
            new(NoteKind.Improved, "Walks past sound-aggro monsters the bestiary knows, not only the ones in its own list."),
        ]),
        new("0.3.29", "Lessons from Maygi's handbook", [
            new(NoteKind.Fixed, "No-items floors: it now tries a Pomander of Serenity, instead of leaving every pomander alone."),
            new(NoteKind.Fixed, "No Rage on floors with knockback disabled, where it does nothing."),
            new(NoteKind.Added, "Title run: a Raising in the bag goes on mid-fight when HP gets critical and none is armed."),
        ]),
        new("0.3.28", "Item Penalty floors: heal to full first", [
            new(NoteKind.Fixed, "With no potions allowed (Item Penalty) past floor 50, it rests to 85-95% HP before each pull instead of 60-75%."),
            new(NoteKind.Fixed, "While resting, the stuck-target watchdog no longer walks it off toward a far monster."),
        ]),
        new("0.3.27", "Pulling away for real",
        [
            new(NoteKind.Fixed, "Pulling a fight away from sleeping monsters now tries five directions and up to 24 yards, until the spot "
                                + "is well clear of their reach and on walkable ground. Before, one direction at 12 yards often had no path, "
                                + "and melee stayed in the fight's spot while the log said it was pulling away."),
            new(NoteKind.Fixed, "The \"pulling ours away\" note only appears when the walk actually starts, with the distance."),
        ]),
        new("0.3.26", "No standing still while HP drains",
        [
            new(NoteKind.Fixed, "Pox is recognised by name too, so Purity goes in on the floor it's caught, not the next one."),
            new(NoteKind.Fixed, "When HP goes down instead of up while waiting (a drain, Item Penalty blocking potions), it stops waiting "
                                + "after 6 seconds instead of 15 and moves on, and logs the statuses that were on it."),
        ]),
        new("0.3.25", "Who's in control, at a glance",
        [
            new(NoteKind.Added, "Badges in the overlay's header: VBM in control, VBM paused and what AutoPalace is doing instead "
                                + "(recovering, turning from a gaze, on the Cairn...), AutoPalace placing the character while VBM fights "
                                + "(dodging, Final Sting), vnavmesh walking, transformed, Raising ready. Hover one for what it means."),
        ]),
        new("0.3.24", "No Steel on top of Steel",
        [
            new(NoteKind.Fixed, "Steel and Strength are no longer used while the last one still has more than two minutes left, "
                                + "on bosses and against dangerous monsters: a new one threw the rest away."),
            new(NoteKind.Fixed, "A Viper's Honed Steel no longer counts as the Pomander of Steel."),
        ]),
        new("0.3.23", "Shared hits, set by set",
        [
            new(NoteKind.Improved, "What other installations measured for each enemy cast now comes per set of ten floors: one name covers "
                                   + "weak and strong monsters alike, and a single figure over every floor hid how hard the deep ones hit "
                                   + "(Rhino Attack: 6% on floors 1-10, 12% typical and up to 88% on 101-110)."),
        ]),
        new("0.3.22", "Rage for packs when Witching is gone",
        [
            new(NoteKind.Improved, "Past floor 100, a pack on us with no Witching left gets a Pomander of Rage while HP is still above half: "
                                   + "floor 138 took two packs after both Witchings went on 136-137, with three Rage never used. "
                                   + "One Rage stays for 187-189."),
            new(NoteKind.Added, "When an emergency potion can't be drunk, the log now says why (none left, Item Penalty, the game refused it)."),
        ]),
        new("0.3.21", "Earlier potions past floor 100",
        [
            new(NoteKind.Improved, "Past floor 100 the emergency Sustaining Potion goes in under 50% HP in a fight, not 30%: "
                                   + "hits of 20-40% took it from above 30% to dead before the potion was ever reached (floor 131)."),
        ]),
        new("0.3.20", "Tanks mitigate before the hit",
        [
            new(NoteKind.Added, "Tanks put up their short cooldown (Raw Intuition, Sheltron, Dark Mind, Camouflage) before a hit known to "
                                + "take 25% or more, and Rampart or the job's big one (Vengeance, Sentinel, Shadow Wall, Nebula) from 40%."),
            new(NoteKind.Added, "With three or more on them past floor 50, tanks keep the short cooldown rolling, and add a big one under 70% HP."),
            new(NoteKind.Fixed, "A Warrior in a fight under 80% HP now always gets Raw Intuition when it's ready: VBM only fit it in "
                                + "when the rotation left a gap. It's learned at level 56, so the first 50 floors or so don't have it."),
        ]),
        new("0.3.19", "Full health before the deep floors' pulls",
        [
            new(NoteKind.Improved, "It stops to get HP back from 70% (60% for tanks and healers), and from 85% past floor 100 and on "
                                   + "careful floors, where two hits can take 40% each (floor 108: Shriek and Rhino Attack). "
                                   + "Out of combat HP comes back in seconds, so the climb barely slows."),
            new(NoteKind.Fixed, "Waiting for HP no longer counts as being stuck: the end of a long wait used to send it walking off at once."),
        ]),
        new("0.3.18", "Back to strength before moving on",
        [
            new(NoteKind.Improved, "Once it stops to get HP back, it waits for a quarter more than where it stopped instead of moving on "
                                   + "the moment 60% returns (floor 96: walked to the Cairn at 60% and a pack finished it)."),
            new(NoteKind.Improved, "After a Pomander of Raising, it waits for 90% HP before the next step instead of walking straight on."),
        ]),
        new("0.3.17", "Quieter about idle plugins",
        [
            new(NoteKind.Fixed, "AutoDuty no longer gets a heads-up in chat at every start while it's idle: only while it's running a duty."),
        ]),
        new("0.3.16", "A setup guide, and update warnings",
        [
            new(NoteKind.Added, "A short setup guide before the first run, and again whenever Start finds a problem: the plugins "
                                + "it needs, the ones that would fight it and why, and a tip to keep a Dalamud collection for AutoPalace."),
            new(NoteKind.Improved, "Start now waits while RotationSolver is on, AutoDuty is running a duty, or VBM and BossModReborn "
                                   + "are both loaded. Pandora's Box and YesAlready can stay on."),
            new(NoteKind.Added, "When a newer version is out, the window, the overlay and the guide blink until you update."),
            new(NoteKind.Improved, "Casters and healers no longer back away from hornets for the whole fight: like everyone, "
                                   + "they step out only around each Final Sting."),
        ]),
        new("0.3.15", "Early hornets and centaurs",
        [
            new(NoteKind.Fixed, "Hornets' Final Sting comes every 22 seconds: tanks and melee now step out of its reach around each one and come back to hit "
                                + "(Palace Hornets on floors 6-9 had killed tanks of three installations)."),
            new(NoteKind.Fixed, "Palace Centaur (floors 26-29, four installations): its pointblank AoE is dodged, and while it's berserk ranged jobs keep away, "
                                + "tanks use Rampart, melee Feint, and anyone under two thirds of their HP drinks."),
        ]),
        new("0.3.14", "Learning from everyone",
        [
            new(NoteKind.Added, "Shared knowledge: every few hours the plugin downloads what all installations learned (casts that hurt, monsters that kill, "
                                + "which play style works per role and set, how long each set takes) and uses it where its own brain knows little."),
            new(NoteKind.Added, "Against made-up data, only what several different installations agree on is shared (one vote per installation), "
                                + "and it only adds caution or fills gaps: what this installation learned itself always comes first."),
            new(NoteKind.Improved, "Behind schedule also when the other installations' pace says the rest of the set won't fit in the hour."),
            new(NoteKind.Improved, "Floor reports now include the play style, the monsters fought and the hits measured (still anonymous)."),
        ]),
        new("0.3.13", "Lust on the deep bosses",
        [
            new(NoteKind.Improved, "From floor 101 every boss gets a Lust, even the last one in the bag: those fights are long, and the clock is the enemy."),
        ]),
        new("0.3.12", "Kirtimukha's hornets",
        [
            new(NoteKind.Fixed, "Lust on a boss now counts only its own Vulnerability Up stacks: a Reaper's Death's Design read as \"10 stacks\" and dropped Lust two seconds in."),
            new(NoteKind.Fixed, "On Spurge and Kirtimukha, Lust stays up until the hornets are dead (unless HP drops under 40%)."),
            new(NoteKind.Fixed, "Tanks and melee chasing an add step away for any cast from the boss itself: Rotten Stench went undodged on floor 120."),
        ]),
        new("0.3.11", "Records on Discord",
        [
            new(NoteKind.Added, "Stopping a run (Stop, or one set at a time) tells the site, so a new best floor reached without a KO is announced on the records channel too."),
        ]),
        new("0.3.10", "Back on the right job",
        [
            new(NoteKind.Improved, "Picking a run back up after an update on a different job than the title run's now changes back to that job's gear set and carries on, instead of stopping to ask."),
        ]),
        new("0.3.9", "Floor 100 after an update",
        [
            new(NoteKind.Fixed, "An update landing right after the floor 100 (or 200) boss no longer reads the result screen as the clock running out: "
                                + "with no enemy left standing it's the set cleared, and the run carries on to 101."),
        ]),
        new("0.3.8", "The Godmother gets the buffs",
        [
            new(NoteKind.Fixed, "Floor 90's boss is fought with Steel and Strength again, even the last ones: keeping them cost an 89% hit from the Godmother."),
        ]),
        new("0.3.7", "Steel and Strength kept for the deep floors",
        [
            new(NoteKind.Improved, "Below floor 100, Steel and Strength go on a dangerous monster only from a full stack of three, and on bosses 10-90 only when "
                                + "it isn't the last one. The rest carry over to floors 101-200, where they matter. Emergencies at low HP still use Steel."),
        ]),
        new("0.3.6", "Hornets first",
        [
            new(NoteKind.Fixed, "A Deep Palace Hornet in the fight is now the target until it dies: its Final Sting has no cast bar and took 99% of a Dancer's HP on floor 109."),
            new(NoteKind.Improved, "Ranged jobs, casters and healers keep out of a hornet's reach while they shoot it down (the move can be outranged)."),
        ]),
        new("0.3.5", "No limited jobs",
        [
            new(NoteKind.Fixed, "Start now refuses limited jobs (Blue Mage, Beastmaster), which the Palace of the Dead turns away, instead of trying anyway."),
        ]),
        new("0.3.4", "Your call after a lost run",
        [
            new(NoteKind.Added, "Settings > Safety > After a lost title run: try again with the same job, switch to another job's gear set and try again, "
                                + "stop outside the Palace, close the game, or close the game and shut the PC down (30s/90s, with a Cancel button)."),
        ]),
        new("0.3.3", "A defensive kit for physical ranged",
        [
            new(NoteKind.Added, "Bard, Machinist and Dancer, with no invulnerability or stun, now reach for Second Wind under half HP, "
                                + "the Dancer's Curing Waltz, and Shield Samba or Tactician when a pack, a big cast or a boss is biting."),
            new(NoteKind.Added, "Dancers heal themselves with Curing Waltz between pulls instead of waiting for HP to come back."),
        ]),
        new("0.3.2", "Faster past floor 100",
        [
            new(NoteKind.Improved, "Past floor 100 the title run goes straight for the Cairn of Passage: no hunting, no coffer detours, "
                                   + "and it walks there as soon as the Cairn opens (it still fights anything that attacks)."),
            new(NoteKind.Improved, "A tighter pace on floors 101-199 (4.6 minutes a floor) so the boss has time; behind schedule, "
                                   + "no Accursed Hoard digging and no pulling fights away from sleeping monsters."),
            new(NoteKind.Fixed, "Pulling a fight away from sleeping monsters: at most three times a floor, never again for a monster "
                                + "that doesn't follow (casters)."),
            new(NoteKind.Fixed, "The set's timer running out is no longer taken for a death caused by the cast going on."),
            new(NoteKind.Added, "AutoPalace writes its own log (autopalace.log in its config folder), since dalamud.log stops at 100 MB."),
        ]),
        new("0.3.1", "More of the deep floors' moves dodged",
        [
            new(NoteKind.Added, "AoEs around the caster are left while they're cast (100-tonze Swing, the Ram's Voice, Tremblor, Cry), "
                                + "and donuts are dodged by getting in close (the Dragon's Voice, Death Spiral)."),
            new(NoteKind.Fixed, "Gazes whose names don't say so are now turned away from too: Hypnotize, Foregone Gleam and the "
                                + "minimum gaze on floors 131-139."),
        ]),
        new("0.3.0", "Floors 141-200: dodging what VBM doesn't know",
        [
            new(NoteKind.Added, "Untelegraphed cones the community marks as directional (the Manticore's Ripper Claw, the Fachan's "
                                + "instant death, Snowclops, Arch Demon, Shabti) are dodged by stepping behind the caster."),
            new(NoteKind.Added, "One monster at a time: a fight that starts next to sleeping monsters is pulled away from them before "
                                + "it turns into four at once."),
            new(NoteKind.Added, "An update check: a chat line and a toast when the repository has a newer AutoPalace."),
            new(NoteKind.Improved, "The interrupt is kept for deadly moves that can be interrupted (the Demon's Charybdis, 90% of max HP) "
                                   + "instead of going on harmless casts."),
            new(NoteKind.Improved, "While chasing an add, a cast known to hit hard gives VBM its feet back to dodge it (Ah Puch's Entropic Flame)."),
            new(NoteKind.Improved, "Instant hits with no cast bar (Final Sting) are logged with who was around."),
        ]),
        new("0.2.0", "Past floor 100: Lonely Explorer on a Warrior",
        [
            new(NoteKind.Added, "A bestiary from day one: every Palace monster's aggro, danger and moves from NecroLens and "
                                + "OfDungeonsDeep, so dangerous monsters and big hits are respected before the first death."),
            new(NoteKind.Added, "Interrupts and stuns for every role: Interject and Low Blow for tanks, Leg Sweep for melee, Head Graze "
                                + "for physical ranged."),
            new(NoteKind.Added, "Paths go around sleeping monsters' aggro ranges (sight cones and proximity) instead of waking them."),
            new(NoteKind.Added, "Sustaining Potions used generously: on the pull against dangerous monsters, whenever the regen wears off "
                                + "with several enemies on us, and almost on cooldown during bosses."),
            new(NoteKind.Added, "Gold and silver coffers near a lit Cairn of Passage are opened on the way out."),
            new(NoteKind.Added, "The Expedition Bishop appraises the Accursed Hoard sacks between runs."),
            new(NoteKind.Added, "Overlay: job and level, potions found and drunk, Accursed Hoard pieces and all sixteen pomanders."),
            new(NoteKind.Improved, "Full pomander stacks for the wall: a fourth pomander in a coffer means using one of ours and taking it."),
            new(NoteKind.Improved, "Lust stays up to five stacks on a boss when HP allows; Intuition when the game says the hoard is here; "
                                   + "no second Witching on a pack already transformed; past floor 100 the last Steel and Strength wait for the boss."),
            new(NoteKind.Improved, "Cold Feet on floor 50 is handled by turning away."),
            new(NoteKind.Fixed, "The Giddy Bomb is no longer pushed into the Godmother while something is casting Self-destruct."),
            new(NoteKind.Fixed, "Floor 100's result screen counts as a cleared set, not a timeout that ended the title run."),
            new(NoteKind.Fixed, "An Entry Point window left open after a reload no longer freezes the run in the hall."),
        ]),
        new("0.1.0", "Welcome to AutoPalace",
        [
            new(NoteKind.Added, "Press Start and AutoPalace runs the Palace of the Dead solo: teleport to Quarrymill, the captain's "
                                + "menus and save slots, every floor, every boss and the way out."),
            new(NoteKind.Added, "A campaign towards floor 200: warm-up sets and aetherpool farming on floors 51-60 first, then the "
                                + "title run from floor 1, coming back to farm when the next floors need stronger gear."),
            new(NoteKind.Added, "A brain that learns on its own from every floor: how hard to pull, when to head straight for the exit, "
                                + "which monsters hurt, and when to panic. It experiments on practice runs and plays it safe on the real one."),
            new(NoteKind.Added, "Pomanders used on purpose: Steel, Strength and Raising before bosses, Sight and Safety past floor 100, "
                                + "Serenity and Purity as cures, Witching and Lust when a pull goes wrong, and never a wasted coffer."),
            new(NoteKind.Added, "Built on BossMod (VBM) for every combat job: its AI, its rotations and its Deep Dungeon module, plus "
                                + "vnavmesh for walking outside and in boss arenas."),
            new(NoteKind.Added, "A watchdog that notices when the character stands still and gets it moving again, and keeps each set "
                                + "inside its 60 minutes."),
            new(NoteKind.Added, "Sustaining Potions bought by itself: when they run low it trades Gelmorran Potsherds at the vendor next "
                                + "to the captain, and plays a practice set to earn more potsherds when there aren't enough for the title run."),
            new(NoteKind.Added, "A dependency check: it tells you after login what's missing, opens the plugin installer on it, warns "
                                + "about plugins that would fight it, and stops safely if VBM or vnavmesh goes away mid-run."),
            new(NoteKind.Added, "Run, Brain, Settings and Diagnostics tabs, and a small overlay with what it's doing right now."),
        ]),
    ];
}
