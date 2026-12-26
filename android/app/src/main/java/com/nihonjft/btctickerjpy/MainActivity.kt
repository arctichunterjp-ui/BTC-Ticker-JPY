package com.nihonjft.btctickerjpy

import android.app.Activity
import android.app.AlertDialog
import android.content.Context
import android.graphics.Canvas
import android.graphics.Color
import android.graphics.Paint
import android.graphics.Path
import android.media.ToneGenerator
import android.media.AudioManager
import android.os.Bundle
import android.os.Handler
import android.os.Looper
import android.os.VibrationEffect
import android.os.Vibrator
import android.text.InputType
import android.view.Gravity
import android.view.View
import android.widget.Button
import android.widget.EditText
import android.widget.LinearLayout
import android.widget.ScrollView
import android.widget.TextView
import org.json.JSONArray
import org.json.JSONObject
import java.net.HttpURLConnection
import java.net.URL
import java.text.NumberFormat
import java.text.SimpleDateFormat
import java.util.Date
import java.util.Locale
import java.util.concurrent.Executors
import kotlin.math.max
import kotlin.math.min
import kotlin.math.roundToLong

private val BG = Color.rgb(32, 32, 32)
private val CARD = Color.rgb(45, 45, 45)
private val ORANGE = Color.rgb(247, 147, 26)
private val GREEN = Color.rgb(46, 204, 113)
private val RED = Color.rgb(231, 76, 60)
private val MUTED = Color.rgb(170, 170, 170)

private fun yen(v: Long): String = "¥" + NumberFormat.getNumberInstance(Locale.JAPAN).format(v)
private fun usd(v: Double): String = "$" + NumberFormat.getNumberInstance(Locale.US).apply { maximumFractionDigits = 0 }.format(v)

/** USD line chart (24h). Shah's design: USD chart, JPY price under it. */
class ChartView(ctx: Context) : View(ctx) {
    var points: List<Double> = emptyList()
        set(value) { field = value; invalidate() }
    private val line = Paint(Paint.ANTI_ALIAS_FLAG).apply { color = ORANGE; strokeWidth = 5f; style = Paint.Style.STROKE }
    private val fill = Paint(Paint.ANTI_ALIAS_FLAG).apply { color = Color.argb(50, 247, 147, 26); style = Paint.Style.FILL }
    private val grid = Paint().apply { color = Color.argb(60, 255, 255, 255); strokeWidth = 1.5f }
    private val text = Paint(Paint.ANTI_ALIAS_FLAG).apply { color = MUTED; textSize = 30f }

    override fun onDraw(c: Canvas) {
        super.onDraw(c)
        c.drawColor(CARD)
        if (points.size < 2) {
            c.drawText("Loading chart…", 30f, height / 2f, text); return
        }
        val lo = points.min(); val hi = points.max(); val range = max(hi - lo, 1.0)
        val padL = 24f; val padR = 24f; val padT = 52f; val padB = 20f
        val w = width - padL - padR; val h = height - padT - padB
        for (i in 0..3) {
            val y = padT + h * i / 3f
            c.drawLine(padL, y, width - padR, y, grid)
        }
        val path = Path(); val area = Path()
        points.forEachIndexed { i, v ->
            val x = padL + w * i / (points.size - 1)
            val y = padT + h * (1 - (v - lo) / range).toFloat()
            if (i == 0) { path.moveTo(x, y); area.moveTo(x, padT + h); area.lineTo(x, y) }
            else { path.lineTo(x, y); area.lineTo(x, y) }
        }
        area.lineTo(width - padR, padT + h); area.close()
        c.drawPath(area, fill); c.drawPath(path, line)
        c.drawText("BTC/USD 24h  High " + usd(hi), padL, 38f, text)
        val lowText = "Low " + usd(lo)
        c.drawText(lowText, width - padR - text.measureText(lowText), 38f, text)
    }
}

data class Candle(val hour: Long, var open: Long, var high: Long, var low: Long, var close: Long)

/**
 * Port of the Windows v1.5 upper-touch exhaustion signal (core/Signal.cs):
 * repeated touches of an upper liquidity zone without a close above the
 * shelf = exhaustion; a later close below the lower pool = SELL/HOLD CASH;
 * acceptance above the shelf cancels; sweep + reclaim of defense = BUY.
 * Auto zones from the first two-thirds of hourly candles built from polls.
 * Price-only signal, not financial advice.
 */
object Signal {
    fun evaluate(closed: List<Candle>, price: Long, alert: Long): Triple<String, String, String> {
        if (closed.size < 12) return Triple("HOLD", "Gathering data (${closed.size}/12 hourly candles)", "")
        val judgeFrom = max(closed.size * 2 / 3, 4)
        var upper = 0L; var defense = Long.MAX_VALUE
        for (i in 0 until min(judgeFrom, closed.size)) {
            upper = max(upper, closed[i].high); defense = min(defense, closed[i].low)
        }
        if (upper <= 0 || defense == Long.MAX_VALUE || defense >= upper)
            return Triple("HOLD", "Gathering data", "")
        var shelf = (upper * 1.02 / 5000.0).roundToLong() * 5000
        if (shelf <= upper) shelf = upper + 5000
        val lower = (defense * 0.99).roundToLong()
        val zones = "Upper ${yen(upper)} · Shelf ${yen(shelf)} · Defense ${yen(defense)} · Lower ${yen(lower)}"
        if (alert in 1 until defense && price in 1..alert)
            return Triple("BUY", "Price at/below your rebuy level", zones)
        var attempts = 0; var inEpisode = false; var accepted = false
        var swept = false; var reclaimed = false
        for (i in judgeFrom until closed.size) {
            val cd = closed[i]
            if (cd.close > shelf) { attempts = 0; inEpisode = false; accepted = true; swept = false; reclaimed = false; continue }
            if (cd.high >= upper * 0.997 && cd.close < upper && !inEpisode) { attempts++; inEpisode = true }
            if (cd.close < upper * 0.99) inEpisode = false
            if (cd.low < lower) swept = true
            if (swept && cd.close > defense) reclaimed = true
        }
        val last = closed.last().close
        return when {
            swept && reclaimed && last > defense -> Triple("BUY", "Lower sweep reclaimed defense (attempts $attempts)", zones)
            attempts >= 2 && last < lower -> Triple("SELL / HOLD CASH", "Upper exhaustion ($attempts attempts) + lower pool broken", zones)
            accepted && attempts == 0 -> Triple("HOLD", "Accepted above shelf — downside bias cancelled", zones)
            attempts >= 2 -> Triple("HOLD", "Exhaustion watch: $attempts upper attempts, lower pool intact", zones)
            else -> Triple("HOLD", "Inside zone (attempts $attempts)", zones)
        }
    }
}

class MainActivity : Activity() {
    private val handler = Handler(Looper.getMainLooper())
    private val exec = Executors.newFixedThreadPool(2)
    private lateinit var priceView: TextView
    private lateinit var subView: TextView
    private lateinit var jpyUnderChart: TextView
    private lateinit var signalView: TextView
    private lateinit var chart: ChartView
    private var lastPrice = 0L
    private var alertFired = false
    private val candles = mutableListOf<Candle>()

    private val prefs get() = getSharedPreferences("ticker", MODE_PRIVATE)
    private var alertPrice: Long
        get() = prefs.getLong("alert", 9_200_000L)
        set(v) = prefs.edit().putLong("alert", v).apply()

    private fun label(text: String, size: Float, color: Int = Color.WHITE, bold: Boolean = false): TextView =
        TextView(this).apply {
            this.text = text; textSize = size; setTextColor(color)
            if (bold) setTypeface(typeface, android.graphics.Typeface.BOLD)
            gravity = Gravity.CENTER
        }

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        loadCandles()
        val root = LinearLayout(this).apply {
            orientation = LinearLayout.VERTICAL; setBackgroundColor(BG)
            setPadding(40, 48, 40, 40)
        }
        root.addView(label("₿  BTC Ticker JPY", 26f, ORANGE, true))
        root.addView(label("bitFlyer BTC/JPY · live", 14f, MUTED))
        priceView = label("¥ —", 44f, Color.WHITE, true).apply { setPadding(0, 36, 0, 0) }
        root.addView(priceView)
        subView = label("Loading…", 15f, MUTED)
        root.addView(subView)

        chart = ChartView(this)
        root.addView(chart, LinearLayout.LayoutParams(-1, 560).apply { topMargin = 40 })
        // Shah's design: JPY price under the USD chart.
        jpyUnderChart = label("¥ —", 30f, ORANGE, true).apply { setPadding(0, 16, 0, 0) }
        root.addView(jpyUnderChart)

        signalView = label("Signal: HOLD", 17f, Color.WHITE, true).apply {
            setBackgroundColor(CARD); setPadding(28, 28, 28, 28)
        }
        root.addView(signalView, LinearLayout.LayoutParams(-1, -2).apply { topMargin = 36 })

        val alertBtn = Button(this).apply {
            text = "Set alert price (${yen(alertPrice)})"
            setOnClickListener { showAlertDialog(this) }
        }
        root.addView(alertBtn, LinearLayout.LayoutParams(-1, -2).apply { topMargin = 28 })
        val refreshBtn = Button(this).apply { text = "Refresh now"; setOnClickListener { refresh() } }
        root.addView(refreshBtn, LinearLayout.LayoutParams(-1, -2).apply { topMargin = 12 })
        root.addView(label("Price-only signal, not financial advice. You decide and place any order yourself.", 12f, MUTED)
            .apply { setPadding(0, 28, 0, 0) })

        // targetSdk 36 enforces edge-to-edge; pad for status/nav bars.
        setContentView(ScrollView(this).apply {
            setBackgroundColor(BG); addView(root)
            setOnApplyWindowInsetsListener { v, insets ->
                @Suppress("DEPRECATION")
                v.setPadding(insets.systemWindowInsetLeft, insets.systemWindowInsetTop,
                    insets.systemWindowInsetRight, insets.systemWindowInsetBottom)
                insets
            }
        })
        refresh()
        handler.postDelayed(object : Runnable {
            override fun run() { refresh(); handler.postDelayed(this, 15_000) }
        }, 15_000)
    }

    private fun showAlertDialog(btn: Button) {
        val input = EditText(this).apply {
            inputType = InputType.TYPE_CLASS_NUMBER
            setText(alertPrice.toString()); setSelection(text.length)
        }
        AlertDialog.Builder(this)
            .setTitle("Set alert price (¥)")
            .setView(input)
            .setPositiveButton("OK") { _, _ ->
                val v = input.text.toString().filter { it.isDigit() }.toLongOrNull()
                if (v != null && v > 0) { alertPrice = v; alertFired = false; btn.text = "Set alert price (${yen(v)})" }
            }
            .setNegativeButton("Cancel", null)
            .show()
    }

    private fun fetch(url: String): String {
        val conn = URL(url).openConnection() as HttpURLConnection
        conn.setRequestProperty("User-Agent", "Mozilla/5.0 (Android) BTCTickerJPY/1.0")
        conn.connectTimeout = 10_000; conn.readTimeout = 10_000
        return conn.inputStream.bufferedReader().readText()
    }

    private fun refresh() {
        exec.execute {
            try {
                val t = JSONObject(fetch("https://api.bitflyer.com/v1/ticker?product_code=BTC_JPY"))
                val ltp = t.getDouble("ltp").roundToLong()
                val bid = t.getDouble("best_bid").roundToLong()
                val ask = t.getDouble("best_ask").roundToLong()
                val vol = t.optDouble("volume_by_product", 0.0)
                handler.post { onPrice(ltp, bid, ask, vol) }
            } catch (e: Exception) {
                handler.post { subView.text = "Network error — retrying…" }
            }
        }
        exec.execute {
            try {
                // Kraken public OHLC, hourly XBT/USD, last 24 closes.
                val o = JSONObject(fetch("https://api.kraken.com/0/public/OHLC?pair=XBTUSD&interval=60"))
                val arr: JSONArray = o.getJSONObject("result").getJSONArray("XXBTZUSD")
                val pts = mutableListOf<Double>()
                for (i in max(0, arr.length() - 24) until arr.length())
                    pts.add(arr.getJSONArray(i).getString(4).toDouble())
                handler.post { chart.points = pts }
            } catch (e: Exception) { /* chart keeps last data */ }
        }
    }

    private fun onPrice(ltp: Long, bid: Long, ask: Long, vol: Double) {
        val arrow = when { lastPrice == 0L || ltp == lastPrice -> "—"; ltp > lastPrice -> "▲"; else -> "▼" }
        val color = when { ltp >= lastPrice -> GREEN; else -> RED }
        val atAlert = ltp >= alertPrice
        priceView.text = "${yen(ltp)} $arrow"
        priceView.setTextColor(if (atAlert) RED else color)
        jpyUnderChart.text = yen(ltp)
        val time = SimpleDateFormat("HH:mm:ss", Locale.JAPAN).format(Date())
        subView.text = "Bid ${yen(bid)} · Ask ${yen(ask)} · Vol ${"%.1f".format(vol)} BTC · $time" +
            if (atAlert) "\nAT YOUR ALERT PRICE ${yen(alertPrice)}" else ""
        if (atAlert && !alertFired) {
            alertFired = true
            try {
                ToneGenerator(AudioManager.STREAM_NOTIFICATION, 80)
                    .startTone(ToneGenerator.TONE_PROP_BEEP, 600)
                (getSystemService(VIBRATOR_SERVICE) as Vibrator)
                    .vibrate(VibrationEffect.createOneShot(400, VibrationEffect.DEFAULT_AMPLITUDE))
            } catch (e: Exception) { }
        }
        if (ltp < alertPrice * 0.995) alertFired = false
        lastPrice = ltp
        addCandle(ltp)
        val closed = candles.filter { it.hour < System.currentTimeMillis() / 3_600_000L }
        val (kind, reason, zones) = Signal.evaluate(closed, ltp, alertPrice)
        signalView.text = "Signal: $kind\n$reason" + if (zones.isNotEmpty()) "\n$zones" else ""
        signalView.setTextColor(when (kind) { "BUY" -> GREEN; "SELL / HOLD CASH" -> RED; else -> Color.WHITE })
    }

    private fun addCandle(price: Long) {
        val hour = System.currentTimeMillis() / 3_600_000L
        val last = candles.lastOrNull()
        if (last == null || last.hour < hour) candles.add(Candle(hour, price, price, price, price))
        else if (last.hour == hour) {
            last.high = max(last.high, price); last.low = min(last.low, price); last.close = price
        }
        while (candles.size > 168) candles.removeAt(0)
        prefs.edit().putString("candles",
            candles.joinToString(";") { "${it.hour},${it.open},${it.high},${it.low},${it.close}" }).apply()
    }

    private fun loadCandles() {
        try {
            prefs.getString("candles", "")?.split(";")?.forEach { line ->
                val p = line.split(",")
                if (p.size == 5) candles.add(Candle(p[0].toLong(), p[1].toLong(), p[2].toLong(), p[3].toLong(), p[4].toLong()))
            }
        } catch (e: Exception) { candles.clear() }
    }
}
