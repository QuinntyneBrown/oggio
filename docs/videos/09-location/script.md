# 09 · Location

## The journey

How close is the library, and when does today begin for this family? Both questions depend on where the household lives. Oggio can answer them with an approximate point and a time zone. The family can give a city, the beginning of a postal code or permission for a single device location request. We'll trace each choice from the question on the phone to the small amount of information saved with the household.

Maya lives in Ottawa. She types the name of the city, continues with setup and later sees Ottawa beside Where you live in Household. Another member of the family might have chosen Use my location and seen Found you near Ottawa. The two paths give the family a recognisable place to check. Neither asks for a street name, a house number or directions to the front door.

## The experience

Start with the empty screen. The heading asks, “Where do you live?” The line beneath says, “We only need a rough area to find what’s near. A city or the start of your postal code is plenty.” The field label stays visible when someone types. Continue is disabled while the answer is empty. Just below, Use my location offers a separate path, ready for anyone who prefers to use their phone.

Choose that second path and watch the waiting state. This is the point where the browser can ask for permission. The location button shows a spinner and the words Finding you. Both that button and Continue stay disabled until the request finishes. Keep the text field read only during the wait. Once the position resolves, a success message names the nearest place in the catalogue, giving Maya a chance to check the result.

## Design system

Use the design system's form field to keep City or postal code, the input and any correction together. The postal code autocomplete setting lets the browser offer a familiar value. Try Springfield, an unsupported example in the invalid mock. The message says, “Try a supported city, postal code or device location.” Associate that text with the field and announce it. Keep Springfield visible so the visitor can see exactly which entry needs attention.

For the successful device reading, the status pill pairs a check mark with the words Found you near Ottawa. Its status role lets a screen reader announce the result without sending focus away from the question. The text carries the meaning in both light and dark themes. On a later visit, look for Saved location in the field. That gives the family a way to recognise an existing answer even after the original text is gone.

## Implementation

The typed path sends one lookup string to the server. The place resolver handles case and surrounding spaces, so Toronto typed in lowercase or with extra spaces resolves to the same catalogue point and zone. Montréal works with its accent. For postal codes, use the longest supported prefix. A full code like M five V, three L nine and its shorter form M five V both give the resolver a prefix it can use.

Device readings take a different route. Round the latitude and longitude to two decimal places in the browser before sending anything. For the Toronto test point, the outgoing values are forty-three point six five and minus seventy-nine point three eight. Send those as strings with the device's named time zone as the third value. The server validates all three. Both paths store just the rounded coordinates and zone in the household's location record.

## Exceptions

Sometimes there's no position to use. If the visitor declines permission or the browser takes longer than ten seconds to answer, say, “Your browser didn’t share a location. Type your city above instead — it works just as well.” Restore manual entry so the family can continue immediately. When the browser lacks location support altogether, the unsupported mock explains how to enter a city or postal code in place of the device action.

A slow reply can arrive after a family has left the question. Ignore it. A late callback must never overwrite a location the visitor has already corrected. Validate coordinates independently on the server as well. Latitude has to stay within ninety degrees either side of the equator. Longitude stops at one hundred and eighty degrees either way. An out of range value or an invalid time zone should produce a bad request.

## Acceptance

For the first test, compare the saved values after entering a city, a short prefix and a full postal code. Check each against its catalogue point and time zone. Verify that the household record contains none of the original text. Send Springfield and confirm the bad request and the inline instruction. Next, simulate a device reading with five decimal places and inspect the outgoing request. Only two decimal places should leave the browser.

Finish by delaying permission, declining it and trying a browser without location support. In every case, make sure the typed path remains available once the wait ends. Complete setup, return through Household and check the saved location indicator. Keeping the existing answer should bring Maya back to the same area. She can now get suggestions for her local day and travel limit while sharing only the detail Oggio needs.
