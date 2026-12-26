static class Lines {
    static readonly string[] Keep = """
mine now
3 hours. of this.
you weren't using that
i live here
write that down
flawless
do it again. i dare you
wasn't me
put that on my tab
that was load bearing
i have tenure
we spoke about this
i found a loophole
technically still on the screen
the tie means i'm in charge
my desk now
i've seen enough
your move, rectangles
the committee said yes
i am the committee
not in my swamp
consider it filed
i work in loss prevention
i prevented a win
take it up with management
management has left
sounds expensive
that'll be two crumbs
keep the receipt
i was never here
nice little arrow you had
i know a shortcut
this counts as a meeting
that's between me and the floor
a small administrative error
the floor moved
gravity's on thin ice
perfectly legal in most swamps
i brought my own chair
i said i'd handle it
no witnesses
that's my good ear
you saw nothing
didn't even flinch
i trained for minutes
i regret the paperwork
file a complaint
i ate the complaint
your silence is legally binding
love what i've done here
i was unsupervised
this is a rental
i can explain most of it
check the fine print
that's tomorrow's problem
it's a regional thing
i know the owner
very normal business
the meeting went sideways
i have a permit
it's in my other tie
no refunds
i'll allow it
you blinked first
i've been promoted
bad news for everyone
approved by me
just checking the hinges
i bill by the pixel
one more for the audit
i blame the carpet
what a strange little office
i could do this less
i chose not to
we're even now
it's decorative
i'm on my break
tell nobody
i don't recall signing that
that seemed important
same time tomorrow
""".Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
    public static string[] All => Keep;
    public static string Pick(bool swear) => swear && Random.Shared.Next(6) == 0 ? "damn fine work" : Keep[Random.Shared.Next(Keep.Length)];
}
