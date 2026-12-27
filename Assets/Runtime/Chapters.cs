using UnityEngine;

public partial class RainGame {
    // Free play has its own in-memory checkpoint, including the choice made
    // at the locker. Neither a restart nor a later chapter writes to Continue.
    bool chapterPlay, chapterStartsInArchive;
    string chapterSnapshot;
    bool SaveStory => !autoTest && !chapterPlay;

    static int PriorTreatments(int n) => n >= 7 ? 7 : n >= 4 ? 3 : n == 3 ? 1 : 0;

    Journal ReadChapter(int n, bool archive){
        if(n < 2 || autoTest) return null;
        string data=PlayerPrefs.GetString(archive ? "custody4.inStacks" : "custody4.log"+n, "");
        if(string.IsNullOrEmpty(data)) return null;
        try {
            return JsonUtility.FromJson<Journal>(data);
        } catch(System.ArgumentException) {
            return null;
        }
    }

    // Only provide evidence from chapters before the selected starting point.
    // The player still has to complete every interaction in the selected chapter.
    static Journal ChapterDefaults(int n, bool kept){
        var j=new Journal {treated=PriorTreatments(n), admitted=n==8, kept=n>=5 && kept};
        if(n>1){
            j.lines.AddRange(new[]{TransferNote,RoutineNote,CheckInNote,OutbreakNote,GuardianNote});
            j.copies.Add("order");
        }
        if(n>2){
            j.lines.Add(CoatNote);
            j.copies.Add("tape");
        }
        if(n>3){
            j.lines.Add(TeacherNote);j.lines.Add(TeacherFollowUp);
            j.copies.Add("receipts");
        }
        if(n>4){
            j.lines.Add(DrawingNote);
            j.copies.Add("locker");j.copies.Add("match");
        }
        if(n>5)j.lines.Add(KnockNote);
        if(n>6)j.lines.Add(ExitNote);
        if(n>7){
            j.copies.AddRange(new[]{"preaccess","review","consentCopy","past1","past2","past3","past4","reverse"});
        }
        return j;
    }

    void SelectChapter(int n, bool archive=false){
        var entry=ReadChapter(n,false);
        if(entry==null || entry.treated!=PriorTreatments(n) || entry.admitted!=(n==8))
            entry=ChapterDefaults(n,chapter>=5 ? log.kept : saved>=5 && ReadChapter(saved,false)?.kept==true);
        Begin(n,visit:entry,archive:archive);
    }

    void RestartChapter(){
        if(chapterPlay)Begin(chapter,visit:JsonUtility.FromJson<Journal>(chapterSnapshot),archive:chapterStartsInArchive);
        else Begin(chapter);
    }
}
