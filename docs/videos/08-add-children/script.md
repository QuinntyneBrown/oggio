# 08 · Add children

## The journey

Think about the difference between an activity a child would love and one the whole family can attend. Oggio needs a little information about each child to answer both questions. Their name helps explain a suggestion, their age helps decide which sessions are suitable, and their interests help order the choices. Setup gathers those details one child at a time so you always know whose answer you're giving.

In Maya's family, Leo is eight. He likes dinosaurs, Lego and swimming. Ada is five and loves animals, painting and dancing. A dinosaur workshop for children aged six and up could sound perfect for Leo and still leave Ada out. Recording their ages separately lets Oggio catch that problem. Recording their interests separately gives Maya a useful explanation when a storytime about animals comes up at the library.

## The experience

Follow the questions for Leo. After Maya tells Oggio that children live at home, she reaches the Children section once the applicable partner questions are complete. The first screen asks for her child's first name. Once she saves Leo, the next heading asks, “How old is Leo?” She enters eight. The following screen asks what Leo loves, and she can choose several interests before continuing to Add another child.

Maya chooses Yes. Notice the small change in the next heading, “What’s your next child’s first name?” The empty field is for Ada. Once Maya enters her name, both the age and interests questions use it. On Ada's last screen, Maya answers No to adding another child. That takes her to the faith question. Both children now have their own complete set of answers, ready for the family to review later.

## Design system

The onboarding shell keeps the question in a consistent place. One field at a time gives the name and the age a clear label. Continue stays disabled while a child's name is blank. For age, use a numeric keyboard on phones and keep the unit visible in the label, Age in years. With a large screen, watch the section list. Children stays current throughout both rounds of questions even as the child's name changes.

On the interests screen, the chip group is labelled with the child's name. Each chip is a toggle button that announces whether it's pressed. Space or Enter changes that choice independently of the others. This lets Maya pick swimming and dinosaurs together. On Add another child, use the option cards instead. Yes and No form a single choice. Pressing the arrow keys moves between the two options and changes the selection.

## Implementation

The server tracks the child number as part of each question's identity. Saving a name, age or set of interests updates that child's answer. A Yes below the limit advances to the next child's name. Keep the same numbering for drafts and saved values so a reload on Ada's interests never restores Leo's choices. Before the family can move on to faith, a household with children needs at least one complete child.

Keep the catalogue in a fixed order. The first nine choices are Animals, Nature walks, Painting, Dancing, Live music, Swimming, Dinosaurs, Lego and Football. More reveals Cooking, Cycling, Theatre, Science, Books and Markets. The server checks every selected label against that list. When a saved answer includes one of the last six, expand the group as soon as the question opens. Maya should be able to see everything she's already selected.

## Exceptions

A newborn gives us a useful test for age. Enter zero and continue. That's a valid answer. A missing value, minus one or eighteen should produce a bad request and the instruction, “Enter an age from zero to seventeen.” Keep the answer visible for correction. The partner question shares a numeric field but has its own range, eighteen through one hundred and twenty. Text, a blank, seventeen or one hundred and twenty-one all fail there.

Two more boundaries matter. Continuing with no interest selected, or submitting an unfamiliar label, should return a bad request with the message “Choose an option.” Keep any valid selections available while the family corrects the answer. After the tenth child, the last question offers only No and explains the limit. If a client still sends Yes, the server rejects it with the same message. There is no eleventh name question.

## Acceptance

Try the two child journey using only the keyboard. Set Leo's interests, choose Yes and give Ada an interest from the expanded list, such as Books. Save it and come back. Books should already be visible and pressed. Verify that Leo's choices stayed intact. Then go back to the first child's final question and change Yes to No. The server should remove the second child's answers as the question path gets shorter.

For the final check, restore both children and compare Household with the suggestions on Today. Leo and Ada should appear with the correct ages. Offer an activity for ages six through twelve and confirm that Ada's age rules it out. Then try a suitable storytime tagged with animals. When that outing is selected, Maya can read exactly why it fits Ada. That's the value of asking about each child individually.
