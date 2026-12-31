package com.thelighthouse.server.night;

import java.util.*;

/**
 * What comes over the radio. Each line answers something the keeper just did and is used
 * once a night. When a situation has no lines left the set stays quiet.
 * From Act IV nobody is on the other end, so those lines are only what the set gives off.
 */
public final class Dispatches {
    public record Line(String id,String text) {}
    private static final Map<String,List<Line>> MARTA=new HashMap<>(), EMPTY=new HashMap<>();
    static {
        marta("loud","I can hear you from here, Daniel. So can he.","Slower. Every step carries on that iron.",
            "Whatever you just did, do not do it twice.");
        marta("hiding","Stay where you are. Count to ten and breathe out.","They come closer while you wait, Daniel. You cannot hide all night.");
        marta("lamp-low","The light is going yellow. I can see it from the mainland.","Your lamp is dropping. Get your hands on the crank.");
        marta("lamp-out","I have lost your light. Daniel, answer me.","It is dark out there. They walk when it is dark.");
        marta("lamp-back","There you are. I have your light again.","Good. Keep it burning.");
        marta("death","You went quiet. I thought I had lost you too.","Go gently this time. Listen before you open anything.",
            "He was on the stairs, was he not? Wait for him to pass.");
        marta("solved","That sounded like something working. Well done.","Thomas never could fix that. You have better hands.");
        marta("failed","Take your hands off it for a moment. Then try again.","Old machines want patience, not strength.");
        empty("loud","(the set crackles in time with your steps)","...slower... every step carries...");
        empty("hiding","(someone on the channel is holding their breath)");
        empty("lamp-low","...I can see it... from the mainland...","(the dial fades with the lamp)");
        empty("lamp-out","(static, and water moving behind it)","...lost your light... answer me...");
        empty("lamp-back","...there you are...");
        empty("death","...thought I had lost you too...","(a second breath under the static)");
        empty("solved","(a reel turns over once and stops)");
        empty("failed","...try again... try again...");
    }
    private static void marta(String when,String... lines){MARTA.put(when,lines("marta",when,lines));}
    private static void empty(String when,String... lines){EMPTY.put(when,lines("set",when,lines));}
    private static List<Line> lines(String who,String when,String... text){
        var list=new ArrayList<Line>();
        for(int i=0;i<text.length;i++)list.add(new Line(who+"-"+when+"-"+(i+1),text[i]));
        return List.copyOf(list);
    }
    public static Optional<Line> next(Night night,String when){
        if(night.act().equals("Act1")||night.dawn())return Optional.empty();
        return (night.marta()?MARTA:EMPTY).getOrDefault(when,List.of()).stream().filter(line->night.say(line.id())).findFirst();
    }

    /** The only things one keeper can ever send to another. */
    public static final List<String> LAST_WORDS=List.of("Do not trust the quiet.","Keep the lamp lit.","He hears the stairs.",
        "They move when you look away.","I should have hidden.","Tell them I held the light.");
    private Dispatches(){}
}
