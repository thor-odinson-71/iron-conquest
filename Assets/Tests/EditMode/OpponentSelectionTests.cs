using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using IronConquest.Core.Strategy;
using NUnit.Framework;
using UnityEngine;

namespace IronConquest.Tests
{
    public class OpponentSelectionTests
    {
        [Test]
        public void ExplicitSelectionsAreReservedAndRandomOpponentsAreUnique()
        {
            var choices=new[] { new OpponentChoice(OpponentMode.Hidden),new OpponentChoice(OpponentMode.Random),
                new OpponentChoice(OpponentMode.Selected,"fabius"),new OpponentChoice(OpponentMode.Hidden),
                new OpponentChoice(OpponentMode.Random),new OpponentChoice(OpponentMode.Hidden) };
            var ids=OpponentSelection.Resolve(choices,42);
            Assert.That(ids.Distinct().Count(),Is.EqualTo(6));
            Assert.That(ids[2],Is.EqualTo("fabius"));
            Assert.That(ids,Is.EqualTo(OpponentSelection.Resolve(choices,42)));
        }

        // Test the actual Unity DTO and mapper without adding a forbidden assembly dependency
        // from the existing Core test assembly to the predefined Assembly-CSharp.
        private static Type GameType(string name) => Assembly.Load("Assembly-CSharp").GetType(name,true);
        private static void Put(object target,string field,object value)
            => target.GetType().GetField(field).SetValue(target,value);
        private static object Read(object target,string field)
            => target.GetType().GetField(field).GetValue(target);

        [Test]
        public void SaveMapperRoundTripPreservesHiddenIdentityAndSeed()
        {
            var playerType=GameType("Player");
            var list=(IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(playerType));
            var player=Activator.CreateInstance(playerType);
            Put(player,"id","player_2");
            Put(player,"displayName","KI 2");
            Put(player,"controlType",Enum.Parse(GameType("PlayerControlType"),"AI"));
            Put(player,"aiDifficulty",Enum.Parse(GameType("AIDifficulty"),"Hard"));
            Put(player,"opponentMode",OpponentMode.Hidden);
            Put(player,"aiPersonalityId","genghis");
            Put(player,"aiDecisionSeed",123456);
            list.Add(player);
            var mapper=GameType("GameSaveMapper");
            var dto=mapper.GetMethod("Capture").Invoke(null,new object[]{list,Array.CreateInstance(GameType("TerritoryData"),0),
                Enum.Parse(GameType("GameState"),"Attacking"),0,0,false});
            string json=JsonUtility.ToJson(dto);
            var restoredDto=JsonUtility.FromJson(json,GameType("SaveGameData"));
            var restored=(IList)mapper.GetMethod("RestorePlayers").Invoke(null,new[]{restoredDto});
            Assert.That(Read(restored[0],"aiPersonalityId"),Is.EqualTo("genghis"));
            Assert.That(Read(restored[0],"aiDecisionSeed"),Is.EqualTo(123456));
            Assert.That(Read(restored[0],"opponentMode"),Is.EqualTo(OpponentMode.Hidden));
            Assert.That(Read(restored[0],"displayName"),Is.EqualTo("KI 2"));
            string reveal=(string)GameType("OpponentRoster").GetMethod("Reveal").Invoke(null,new object[]{restored});
            Assert.That(reveal,Does.Contain("Dschingis Khan"));
            Assert.That(Read(restored[0],"displayName"),Is.EqualTo("KI 2"));
        }

        [Test]
        public void LegacyJsonKeepsPublicNameAndUsesClassicAi()
        {
            // Previous save format, explicitly without any personality fields.
            string json="{\"players\":[{\"id\":\"player_1\",\"displayName\":\"Alter Gegner\",\"controlType\":1,\"aiDifficulty\":2,\"bonusCards\":[]}]}";
            var dto=JsonUtility.FromJson(json,GameType("SaveGameData"));
            var restored=(IList)GameType("GameSaveMapper").GetMethod("RestorePlayers").Invoke(null,new[]{dto});
            Assert.That(Read(restored[0],"opponentMode"),Is.EqualTo(OpponentMode.Classic));
            Assert.That(Read(restored[0],"aiPersonalityId"),Is.Null);
            Assert.That(Read(restored[0],"displayName"),Is.EqualTo("Alter Gegner"));
        }
    }
}
