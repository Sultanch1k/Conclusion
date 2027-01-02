using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;

public class Words54Tests
{
    static string En(string s)=>Words.Into("en",s);
    [Test] public void WholePhrasesFramesAndNumbers()
    {
        Assert.AreEqual("The storehouse is full",En("Комора повна"));
        Assert.AreEqual("You need 20 coins",En("Потрібно 20 монет"));
        Assert.AreEqual("You need 1 450 coins".Replace(" 450","450"),En("Потрібно 1450 монет"));
        Assert.AreEqual("Built  •  Stone house",En("Збудовано  •  Кам’яниця"));
        Assert.AreEqual("Errand accepted  •  ‹J›",En("Доручення прийнято  •  ‹J›"));
        Assert.AreEqual("Mostyshche, yard 7",En("Мостище, двір 7"));
        Assert.AreEqual("plain English",En("plain English"));
        Assert.IsFalse(Regex.IsMatch(En("Щось зовсім нове від Оленки"),"[а-яіїєґА-ЯІЇЄҐ]"),"never half in another alphabet");
    }
    [Test] public void EveryPhraseOfTheListIsRead()
    {
        var bad=Resources.Load<TextAsset>("Words/en").text.Split('\n').Where(l=>l.Contains('\t')).Select(l=>l.Split('\t')).Where(p=>Regex.IsMatch(p[1],"[а-яіїєґА-ЯІЇЄҐ]")).Select(p=>p[0]).ToArray();
        Assert.IsEmpty(bad);
    }
    // What the bots were told in long games, read in English: the log shows the words that nobody has translated.
    [Test,Explicit] public void WhatTheGameSays()
    {
        Words.Forget(); var clock=System.Diagnostics.Stopwatch.StartNew(); var lines=File.ReadAllLines("D:/CONCLUSION/Checks/says.txt"); var made=lines.Select(l=>l+"\t"+En(l)).ToArray();
        Debug.Log($"WORDS {lines.Length} lines {clock.ElapsedMilliseconds} ms, unknown {Words.Missed.Count}");
        File.WriteAllLines("D:/CONCLUSION/Checks/says-en.txt",made); File.WriteAllLines("D:/CONCLUSION/Checks/says-missed.txt",Words.Missed);
    }
}
