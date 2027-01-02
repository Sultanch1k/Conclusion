using System;
using System.Linq;
using Conclusion.World;
using NUnit.Framework;
using UnityEngine;

public class LessonTests
{
    static Course[] All=>(Course[])Enum.GetValues(typeof(Course));

    [Test] public void EveryCourseHasALessonAndEnoughQuestions()
    {
        var rules=new CourseRules();
        foreach(var c in All)
        {
            var l=Lessons.Of(c);
            Assert.GreaterOrEqual(l.pages.Length,4,c.ToString());
            Assert.Greater(l.questions.Length,rules.questions,c.ToString());
            Assert.AreEqual(l.questions.Length,l.questions.Select(q=>q.ask).Distinct().Count(),c.ToString());
            foreach(var q in l.questions)
            {
                Assert.AreEqual(3,q.answers.Distinct().Count(),q.ask);
                Assert.True(q.answers.All(a=>!string.IsNullOrWhiteSpace(a)),q.ask);
            }
            Assert.False(l.pages.Concat(l.questions.Select(q=>q.ask)).Any(t=>t.Contains('—')),c.ToString());
        }
        Assert.AreEqual(All.Length,rules.deeds.Length);
        Assert.LessOrEqual(rules.enough,rules.questions);
        Assert.AreEqual(1,rules.lesson+rules.practice+rules.feat+rules.word,.001f,"The lesson, the deed, the trial and a good word together are enough");
    }

    [Test] public void APaperIsTheSameOnEveryComputerAndMixesTheAnswers()
    {
        var first=new int[3];
        for(int n=1;n<200;n++)
        {
            var a=ExamPaper.Of(Course.Trade,n,5);
            var b=ExamPaper.Of(Course.Trade,n,5);
            Assert.AreEqual(5,a.Select(x=>x.asked).Distinct().Count());
            for(int i=0;i<a.Length;i++)
            {
                Assert.AreSame(a[i].asked,b[i].asked);
                Assert.AreEqual(a[i].order,b[i].order);
                first[Array.IndexOf(a[i].order,0)]++;
            }
        }
        // The right answer is not always at the same place.
        foreach(int n in first) Assert.Greater(n,230);
    }

    [Test] public void AGoodWordOfATraderNeverTurnsIntoMoneyFromNothing()
    {
        var good=new Good{item=Item.Wood,price=20,target=30};
        for(int skill=0;skill<=7;skill++)
            for(int stock=1;stock<60;stock++)
                Assert.GreaterOrEqual(LocalMarket.Price(good,stock,skill,true,1),LocalMarket.Price(good,stock-1,skill,false,1),$"skill {skill} stock {stock}");
    }
}
