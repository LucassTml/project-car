using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// A hand-written customer. cars = wishes in order (ids, or van/moto/car/cheap); the first that exists and can have the fault wins.
public class StoryJob { public string id, girl, cars, lesson, need = "", subject, letter, hello, say, more, thanks, via = "email"; public string[] faults; public float pay; public Action done; }
public class LessonInfo { public string id, title, text, gol; public string[] fams; }

/// The learning curve: story jobs in order, what each one teaches, and how that helps with the Gol.
public static class Campaign
{
    public static readonly List<StoryJob> Jobs_ = new List<StoryJob>(); public static readonly List<LessonInfo> Lessons = new List<LessonInfo>(); static float next;
    static Campaign() { CampaignData.Make(); }
    public static StoryJob Job(string id) { return string.IsNullOrEmpty(id) ? null : Jobs_.Find(j => j.id == id); }
    public static LessonInfo Lesson(string id) { return Lessons.Find(l => l.id == id); }

    static CarDef PickCar(StoryJob s)
    {
        var fs = s.faults.Select(Faults.Get).ToList(); Func<CarDef, bool> ok = d => fs.All(f => Faults.Fits(f, d)); int seed = Mathf.Abs(Animator.StringToHash(s.id));
        foreach (var w in s.cars.Split(' ')) { var l = w == "van" ? PartDB.Cars.Where(c => c.kind == Kind.Van && ok(c)).ToList() : w == "moto" ? PartDB.Cars.Where(c => c.kind == Kind.Moto && ok(c)).ToList() : w == "car" || w == "cheap" ? PartDB.Cars.Where(c => c.kind == Kind.Car && ok(c) && (w == "car" || c.price < 16000)).ToList() : PartDB.Cars.Where(c => c.id == w && ok(c)).ToList(); if (l.Count > 0) return l[seed % l.Count]; }
        return PartDB.Cars.Find(c => ok(c));
    }
    public static Job Offer(StoryJob s)
    {
        var d = PickCar(s); if (d == null) return null; string nm = Cast.Name(s.girl); return new Job { story = s.id, girl = s.girl, who = nm, car = d.id, faults = s.faults, labour = s.pay, day = Game.I.day, via = s.via, subject = s.subject, colorH = Mathf.Repeat(Mathf.Abs(Animator.StringToHash(s.id)) * .0137f, 1), tow = s.faults.Any(f => Faults.Get(f).dead), text = s.letter + "\n\nO carro: " + d.name + ", " + d.year + ".\nMão de obra: " + Game.Brl(s.pay) + ", mais as peças ruins de verdade.\n\n" + nm };
    }
    static bool Around(string id) { return Jobs.I.offers.Any(o => o.story == id) || Jobs.I.later.Any(o => o.story == id) || Jobs.I.cur != null && Jobs.I.cur.story == id; }
    /// Makes sure this story customer is waiting for an answer.
    public static void Push(string id) { var s = Job(id); if (s == null || Story.Has("job_" + id) || Around(id)) return; var j = Offer(s); if (j == null) { Debug.LogWarning("no car fits " + id); Story.Set("job_" + id); return; } Jobs.I.offers.Insert(0, j); Sort(); Game.I.Say("E-mail novo no computador: " + j.who, UI.Yellow); Sfx.Play("coin", .6f); }
    /// Keeps two or three story customers in the mailbox, in learning order.
    public static void Tick()
    {
        if (!Quests.Done("tutorial")) return; next -= .4f; if (next > 0) return; next = Coach.Early ? 2 : 6; Sort(); if (Jobs.I.offers.Count(o => o.story != "") >= (Coach.Early ? 1 : 2) || Coach.Early && Jobs.I.cur != null) return; int open = 0; foreach (var s in Jobs_) { if (Story.Has("job_" + s.id)) continue; if (Around(s.id)) { if (++open >= 3) return; continue; } if (Story.V("wait_" + s.id) >= Game.I.day || !Story.Ok(s.need, s.girl) || Jobs.I.offers.Any(o => o.girl == s.girl) || Jobs.I.later.Any(o => o.girl == s.girl)) { if (++open >= 6) return; continue; } Push(s.id); return; }
        if (Jobs.I.offers.Count == 0) Jobs.I.Offer(1);
    }
    /// Story mail first, in the order of the story, so that the person a quest talks about is always on top.
    static void Sort() { var l = Jobs.I.offers; if (l.Count < 2) return; var s = l.OrderBy(o => { int i = Jobs_.FindIndex(j => j.id == o.story); return i < 0 ? 999 : i; }).ToList(); l.Clear(); l.AddRange(s); }
    public static void Finished(Job j) { Story.Set("job_" + j.story, Mathf.Max(1, Game.I.day)); Story.Add("storyjobs", 1); var s = Job(j.story); if (s != null && s.done != null) s.done(); }
    public static void Again(Job j) { Story.Set("wait_" + j.story, Game.I.day); }
    /// The page that sums up what this job taught.
    public static void Teach(Job j) { var s = Job(j.story); if (s == null || s.lesson == null || Story.Lessons.Contains(s.lesson)) return; Story.Learn(s.lesson); if (Game.I.panel == null) Game.I.Open(new Notebook(1, s.lesson)); }

    // ---------------- the Gol, system by system
    static bool Good(Slot s) { return s != null && s.part && s.part.cond > .3f && s.Tight && s.RightTag; }
    public static Car Gol { get { return Car.All.Find(c => c && c.owned && c.def.id == "gol"); } }
    public static void Progress(LessonInfo l, out int have, out int all) { have = all = 0; if (l.fams == null) return; var g = Gol; Motor m = g && g.motor ? g.motor : Workshop.OnStand; foreach (var a in new Assembly[] { m, g }) if (a) foreach (var s in a.slots) if (l.fams.Contains(s.def.fam)) { all++; if (Good(s)) have++; } }
    public static void Total(out int have, out int all) { have = all = 0; var g = Gol; Motor m = g && g.motor ? g.motor : Workshop.OnStand; foreach (var a in new Assembly[] { m, g }) if (a) foreach (var s in a.slots) { all++; if (s.part && s.Tight) have++; } }
}
