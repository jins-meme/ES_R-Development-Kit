package com.jins_jp.meme.core.data

/**
 * 画面に出すメガネの電池残量を決める。残量(0〜5、0 は充電中)は全データパケットに乗ってくるが、
 * 段の境目では 3,3,3,2,3,2,2,3,… と揺れるので、[window] パケットごとに一番多かった値(同数なら低い方)だけを出す。
 * まだ分からないとき(-1)は、待たせないよう最初のパケットの値をすぐ出し、そこから数え直す。
 * Windows(MainForm.VoteBattery)・Mac・iOS と同じ決め方。
 */
class BatteryVote(private val window: Int = WINDOW) {

    /** 画面に出す残量(0〜5、-1 = まだ分からない) */
    var level: Int = -1
        private set

    private val votes = IntArray(STEPS + 1)
    private var count = 0

    /** パケット 1 つの残量を数える。範囲外の値は数えない。出す値が変わったら true */
    fun add(raw: Int): Boolean {
        if (raw !in 0..STEPS) return false
        val before = level
        if (level < 0) {
            votes.fill(0)
            count = 0
            level = raw
        }
        votes[raw]++
        if (++count >= window) {
            var best = 0
            for (v in 1..STEPS) if (votes[v] > votes[best]) best = v
            votes.fill(0)
            count = 0
            level = best
        }
        return level != before
    }

    /** 切断したとき: 分からない(-1)に戻す(次に繋いだ端末の残量と取り違えない) */
    fun reset() {
        level = -1
        votes.fill(0)
        count = 0
    }

    companion object {
        /** 残量の段の数(0〜5) */
        const val STEPS = 5

        /** 決め直す間隔(パケット数。100Hz で 5 秒、50Hz で 10 秒) */
        const val WINDOW = 500
    }
}
